using System;
using System.Collections;
using System.Collections.Generic;
using CriticalImpulse.Domain;
using UnityEngine;

namespace CriticalImpulse.Presentation
{
    public sealed class GameController : MonoBehaviour
    {
        private const float OpponentPause = 0.30f;

        [SerializeField] private MainMenuView menu;
        [SerializeField] private GameTableView table;
        [SerializeField] private UiPalette palette;
        [SerializeField, Min(1)] private int targetFrameRate;
        [SerializeField] private OpponentProfile opponent;
        [SerializeField] private DuelMenuView duelMenu;
        [SerializeField] private DuelTableView duelTable;

        private ExperimentOptions options;
        private DuelPlayback playback;
        private MatchEngine match;
        private Dictionary<DuelPanel, Action> inputHandlers;
        private DuelControls controls;
        private ImpulseType? selectedClaim;
        private Participant selectedTarget;
        private bool resolving;

        private void Awake()
        {
            UiStyle.Use(palette);
            UiTheme.Apply(menu.GetComponentInParent<Canvas>().transform);
            var sound = new GameAudio(gameObject);
            playback = new DuelPlayback(table, duelTable, sound);
            var startLabel = menu.StartButton
                .GetComponentInChildren<UnityEngine.UI.Text>(true);
            options = new ExperimentOptions(menu, startLabel.font, sound);
            duelMenu.Configure(opponent, table.CellCount);
            table.ConfigureArt();
            duelTable.Configure(table, opponent, UseModule, PassReaction);
            Application.targetFrameRate = targetFrameRate;
            inputHandlers = new Dictionary<DuelPanel, Action>
            {
                [DuelPanel.Declaration] = ReadClaimInput,
                [DuelPanel.Response] = ReadResponseInput
            };

            ConnectControls();
            ReturnToMenu();
        }

        private void ConnectControls()
        {
            menu.StartButton.onClick.AddListener(StartExperiment);
            table.RestartButton.onClick.AddListener(StartExperiment);
            table.MenuButton.onClick.AddListener(ReturnToMenu);
            duelTable.ExitRoundButton.onClick.AddListener(ReturnToMenu);
            duelTable.ClaimStableButton.onClick.AddListener(
                () => SelectDeclaration(claim: ImpulseType.Stable));
            duelTable.ClaimCriticalButton.onClick.AddListener(
                () => SelectDeclaration(claim: ImpulseType.Critical));
            duelTable.TargetSelfButton.onClick.AddListener(
                () => SelectDeclaration(target: match?.Player));
            duelTable.TargetOpponentButton.onClick.AddListener(
                () => SelectDeclaration(target: match?.Opponent));
            duelTable.FireButton.onClick.AddListener(SubmitClaim);
            duelTable.TrustButton.onClick.AddListener(
                () => Respond(ResponseChoice.Trust));
            duelTable.MeasureButton.onClick.AddListener(
                () => Respond(ResponseChoice.Measure));
            menu.KeyboardHintsToggle.onValueChanged.AddListener(
                table.SetKeyboardHintsVisible);
            table.SetKeyboardHintsVisible(menu.KeyboardHintsToggle.isOn);
        }

        private void Update()
        {
            if (match == null)
            {
                UpdateMenu();
                return;
            }

            if (resolving) return;
            if (ExperimentInput.CancelPressed)
            {
                ReturnToMenu();
                return;
            }

            if (ExperimentInput.HandleFocus(table.transform)) return;
            if (inputHandlers.TryGetValue(controls.Panel, out Action readInput))
                readInput();
        }

        private void UpdateMenu()
        {
            if (options.IsOpen)
            {
                if (ExperimentInput.CancelPressed) options.Close();
                else options.HandleFocus(menu.transform);
                return;
            }

            if (menu.HandleRulesKeyboard() ||
                options.HandleFocus(menu.transform)) return;
            if (ExperimentInput.SubmitPressed) StartExperiment();
        }

        private void ReadClaimInput()
        {
            var (claim, target) = ExperimentInput.ReadDeclaration(
                match.Player, match.Opponent);
            SelectDeclaration(claim, target);
            if (ExperimentInput.SubmitPressed) SubmitClaim();
        }

        private void ReadResponseInput()
        {
            var response = ExperimentInput.ReadResponse();
            if (response.HasValue) Respond(response.Value);
        }

        private void StartExperiment()
        {
            if (menu.RulesOpen || options.IsOpen || resolving ||
                (match != null && !match.IsOver)) return;

            var random = new System.Random();
            var volt = options.CreateOpponent(random,
                opponent.MeasurementChance);
            match = new MatchEngine(table.SegmentCount, opponent.Measurements,
                table.CellCount, opponent.CriticalCells, volt, random,
                options.EnabledModules());
            ClearSelection();
            menu.Hide();
            duelTable.PrepareMatch(match, options.DifficultyName);
            playback.Start();
            ShowTurn();
        }

        private void ReturnToMenu()
        {
            if (resolving) return;
            StopAllCoroutines();
            match = null;
            controls = default;
            playback.Stop();
            table.gameObject.SetActive(false);
            menu.Show();
            ExperimentInput.ClearFocus();
        }

        private void ClearSelection()
        {
            selectedClaim = null;
            selectedTarget = null;
            ExperimentInput.ClearFocus();
        }

        private void SelectDeclaration(ImpulseType? claim = null,
            Participant target = null)
        {
            if ((!claim.HasValue && target == null)
                || !CanPlay(DuelPanel.Declaration)) return;
            selectedClaim = claim ?? selectedClaim;
            selectedTarget = target ?? selectedTarget;
            duelTable.ShowSelection(selectedClaim, selectedTarget);
            if (!ExperimentInput.SubmittingSelection)
                ExperimentInput.ClearFocus();
        }

        private void SubmitClaim()
        {
            if (!CanPlay(DuelPanel.Declaration)
                || !selectedClaim.HasValue || selectedTarget == null) return;
            ContinueMatch(match.Declare(match.Player, selectedClaim.Value,
                selectedTarget));
        }

        private void Respond(ResponseChoice response)
        {
            if (!CanPlay(DuelPanel.Response) ||
                (response == ResponseChoice.Measure
                && !controls.CanMeasure)) return;
            ContinueMatch(match.Respond(match.Player, response));
        }

        private void UseModule(int index)
        {
            if (resolving || !controls.PlayerDecides) return;
            StepFeedback feedback = match.TryUseModule(match.Player, index);
            if (feedback != null) ContinueMatch(feedback);
        }

        private void PassReaction()
        {
            if (!CanPlay(DuelPanel.Reaction)) return;
            ContinueMatch(match.PassReaction(match.Player));
        }

        private bool CanPlay(DuelPanel panel) =>
            !resolving && controls.Panel == panel;

        private void ContinueMatch(StepFeedback feedback)
        {
            if (feedback.Resolution == null
                && match.DecisionParticipant == match.Player)
            {
                playback.ShowFeedback(feedback);
                ShowTurn();
                return;
            }

            resolving = true;
            ExperimentInput.ClearFocus();
            StartCoroutine(PlaySteps(feedback));
        }

        private IEnumerator PlaySteps(StepFeedback feedback)
        {
            while (true)
            {
                playback.ShowFeedback(feedback);
                if (feedback.Resolution != null)
                {
                    yield return playback.Play(match, feedback.Resolution);
                    ClearSelection();
                }

                if (match.IsOver ||
                    match.DecisionParticipant == match.Player)
                    break;
                ShowTurn();
                yield return new WaitForSecondsRealtime(OpponentPause);
                feedback = match.AdvanceOpponent();
            }

            resolving = false;
            if (match.IsOver)
            {
                controls = default;
                playback.ShowResult(match);
            }
            else ShowTurn();
        }

        private void ShowTurn()
        {
            controls = new DuelControls(match);
            duelTable.ShowTurn(match, controls, selectedClaim, selectedTarget);
        }
    }
}
