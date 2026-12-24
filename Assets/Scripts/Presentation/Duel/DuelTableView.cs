using System;
using System.Collections.Generic;
using CriticalImpulse.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    public sealed class DuelTableView : MonoBehaviour
    {
        private static readonly Dictionary<MatchPhase, Func<MatchEngine, string>>
            ReactionContexts = new Dictionary<MatchPhase, Func<MatchEngine, string>>
            {
                [MatchPhase.ModuleReaction] = DescribePendingModule,
                [MatchPhase.TrustReaction] = _ => "Вашему заявлению доверились.",
                [MatchPhase.DamageReaction] = match =>
                    $"Возможный урон: {match.PendingDamage} сегм."
            };

        [SerializeField] private GameObject declarationGroup;
        [SerializeField] private GameObject responseGroup;
        [SerializeField] private GameObject resultOverlay;
        [SerializeField] private Text statusText;
        [SerializeField] private Text queueText;
        [SerializeField] private Text playerTokensText;
        [SerializeField] private Text opponentTokensText;
        [SerializeField] private Text responsePromptText;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultStatsText;
        [SerializeField] private Text measurementHintText;
        [SerializeField] private Button claimStableButton;
        [SerializeField] private Button claimCriticalButton;
        [SerializeField] private Button targetSelfButton;
        [SerializeField] private Button targetOpponentButton;
        [SerializeField] private Button fireButton;
        [SerializeField] private Button trustButton;
        [SerializeField] private Button measureButton;
        [SerializeField] private Button exitRoundButton;
        [SerializeField] private Text opponentNameText;
        [SerializeField] private Text opponentSegmentsText;

        private GameTableView table;
        private OpponentProfile opponent;
        private DuelModulesView modules;
        private Text difficultyText;
        private RectTransform reactionPanel;
        private Text reactionPrompt;
        private Button passButton;
        private Participant player;
        private Participant opponentParticipant;
        private Dictionary<DuelPanel,
            Action<MatchEngine, DuelControls, ImpulseType?, Participant>>
            panelRenderers;

        public Button ClaimStableButton => claimStableButton;
        public Button ClaimCriticalButton => claimCriticalButton;
        public Button TargetSelfButton => targetSelfButton;
        public Button TargetOpponentButton => targetOpponentButton;
        public Button FireButton => fireButton;
        public Button TrustButton => trustButton;
        public Button MeasureButton => measureButton;
        public Button ExitRoundButton => exitRoundButton;

        public void Configure(GameTableView view, OpponentProfile profile,
            Action<int> useModule, Action pass)
        {
            table = view;
            opponent = profile;
            opponentNameText.text = profile.Title;
            opponentSegmentsText.text = $"Сегменты {profile.GenitiveName}";
            difficultyText = UiWidgets.Label(transform, statusText.font,
                "Difficulty", string.Empty, 1210, 105, 298, 26, 18);
            difficultyText.color = UiStyle.Muted;
            modules = new DuelModulesView(transform, statusText.font,
                useModule);

            reactionPanel = UiWidgets.Panel(transform, "ReactionPanel",
                60, 690, 1480, 133);
            reactionPrompt = UiWidgets.Label(reactionPanel, statusText.font,
                "ReactionPrompt", string.Empty, 25, 16, 1050, 98, 23,
                TextAnchor.MiddleLeft);
            passButton = UiWidgets.Button(reactionPanel, statusText.font,
                "SkipReaction", "Пропустить", 1130, 37, 325, 59);
            passButton.onClick.AddListener(() => pass());
            reactionPanel.gameObject.SetActive(false);
            panelRenderers = new Dictionary<DuelPanel,
                Action<MatchEngine, DuelControls, ImpulseType?, Participant>>
            {
                [DuelPanel.Declaration] = (_, _, claim, target) =>
                    ShowSelection(claim, target),
                [DuelPanel.Response] = (match, controls, _, _) =>
                    ShowResponse(match, controls.CanMeasure),
                [DuelPanel.Reaction] = (match, _, _, _) => ShowReaction(match),
                [DuelPanel.Opponent] = (_, _, _, _) =>
                    reactionPrompt.text = $"{opponent.Name} принимает решение…"
            };
        }

        public void PrepareMatch(MatchEngine match, string difficulty)
        {
            player = match.Player;
            opponentParticipant = match.Opponent;
            table.BindParticipants(player, opponentParticipant);
            gameObject.SetActive(true);
            resultOverlay.SetActive(false);
            exitRoundButton.gameObject.SetActive(true);
            difficultyText.text = difficulty;
            table.SetEventLog(string.Empty);
            table.SetVoltLine("Вольт: «Начинаем эксперимент».", false);
            modules.Clear();
        }

        internal void ShowTurn(MatchEngine match, DuelControls controls,
            ImpulseType? claim, Participant target)
        {
            UpdateIndicators(match);
            ShowPanels(match, controls);
            string phase = match.CurrentParticipant == player
                ? "Ваш ход" : $"Ход {opponent.GenitiveName}";
            statusText.text = $"Цикл {match.CycleNumber}   ·   {phase}";
            statusText.color = table.ParticipantColor(match.CurrentParticipant);
            if (match.Phase == MatchPhase.DamageReaction)
                table.SetGeneratorIndicator(UiStyle.Opponent, "К");
            else table.SetGeneratorIndicator(UiStyle.Muted);

            if (panelRenderers.TryGetValue(controls.Panel, out var render))
                render(match, controls, claim, target);
        }

        private void ShowResponse(MatchEngine match, bool canMeasure)
        {
            string target = match.CurrentTarget == match.CurrentParticipant
                ? "свой стабилизатор" : "ваш стабилизатор";
            responsePromptText.text = $"{opponent.Name} заявляет " +
                $"«<b>{CellName(match.CurrentClaim)}</b>»\nЦель — {target}";

            measurementHintText.text = canMeasure
                ? "Расходует один жетон" : "Нет жетонов";
            measureButton.interactable = canMeasure;
        }

        private static string DescribePendingModule(MatchEngine match) =>
            match.PendingModule is ModuleId module
                ? $"Соперник применяет «{ModuleCatalog.Get(module).Name}»."
                : "Соперник применяет прибор.";

        private void ShowReaction(MatchEngine match)
        {
            string modulesHint = modules.AvailableModuleDetails();
            reactionPrompt.text = ReactionContexts.TryGetValue(match.Phase,
                out var describe)
                ? $"{describe(match)}\n{modulesHint}" : modulesHint;
        }

        public void ShowSelection(ImpulseType? claim, Participant target)
        {
            UiStyle.SetSelected(claimStableButton, claim == ImpulseType.Stable,
                UiStyle.Player);
            UiStyle.SetSelected(claimCriticalButton,
                claim == ImpulseType.Critical, UiStyle.Player);
            UiStyle.SetSelected(targetSelfButton, target == player,
                UiStyle.Player);
            UiStyle.SetSelected(targetOpponentButton,
                target == opponentParticipant, UiStyle.Opponent);

            fireButton.interactable = claim.HasValue && target != null;
        }

        internal void LockInput(MatchEngine match) =>
            ShowPanels(match, default);

        private void ShowPanels(MatchEngine match, DuelControls controls)
        {
            var panel = controls.Panel;
            bool reacting = panel == DuelPanel.Reaction;
            declarationGroup.SetActive(panel == DuelPanel.Declaration);
            responseGroup.SetActive(panel == DuelPanel.Response);
            reactionPanel.gameObject.SetActive(reacting ||
                panel == DuelPanel.Opponent);
            passButton.gameObject.SetActive(reacting);
            exitRoundButton.interactable = controls.PlayerDecides;
            modules.Show(match, controls.PlayerDecides);
        }

        public void ShowModuleEvent(string message) =>
            table.SetEventLog(message);

        public void ShowResolution(TurnResolution result, string moduleEvent)
        {
            bool critical = result.Actual == ImpulseType.Critical;
            table.SetGeneratorIndicator(critical ? UiStyle.Opponent
                : UiStyle.Player, critical ? "К" : "С");

            if (result.Grounded)
            {
                string grounded = $"{CellName(result.Actual)} ячейка " +
                    "заземлена. Ход переходит сопернику.";
                ShowResolutionLog(grounded, moduleEvent);
                return;
            }

            bool measured = result.Response == ResponseChoice.Measure;
            string response = result.Author == player
                ? $"{opponent.Name} {(measured ? "измерил" : "доверился")}."
                : measured ? "Вы измерили." : "Вы доверились.";
            string log = $"{response} {CellName(result.Actual)} ячейка.\n" +
                ResolutionEffect(result);
            ShowResolutionLog(log, moduleEvent);

            string line = result.Exposed
                ? "Измерение всё прояснило."
                : result.DamagedParticipant == opponentParticipant
                    ? "Мой стабилизатор ещё держится!"
                    : result.DamagedParticipant == player
                        ? "Отличный разряд!" : "Эксперимент продолжается.";
            table.SetVoltLine($"{opponent.Name}: «{line}»", true);
        }

        private void ShowResolutionLog(string result, string moduleEvent) =>
            table.SetEventLog(string.IsNullOrEmpty(moduleEvent)
                ? result : $"{moduleEvent}\n{result}");

        private string ResolutionEffect(TurnResolution result)
        {
            string effect = DamageMessage(result);
            if (result.Exposed) effect = "Импульс отменён. " + effect;
            if (result.Shielded) effect += " Защита поглотила 1 сегм. урона.";
            if (result.AwardedModule.HasValue)
            {
                string module = ModuleCatalog.Get(result.AwardedModule.Value)
                    .Name;
                effect += $" Получен «{module}».";
            }
            if (result.BlockedOtherModule)
                effect = "Обычные модули цели заблокированы на её ход.";
            if (result.RepeatTurn) effect = "Участник сохраняет ход.";
            if (result.RestoredMeasurement) effect += " Жетон восстановлен.";
            return effect;
        }

        private string DamageMessage(TurnResolution result)
        {
            if (result.DamagedParticipant == null) return "Без урона.";

            string subject = result.DamagedParticipant == player
                ? "Вы теряете" : $"{opponent.Name} теряет";
            return $"{subject} {result.DamageAmount} сегм.";
        }

        public void ShowResult(MatchEngine match, bool playerWon)
        {
            UpdateIndicators(match);
            statusText.text = "Дуэль завершена";
            statusText.color = UiStyle.Text;
            LockInput(match);
            exitRoundButton.gameObject.SetActive(false);
            resultOverlay.transform.SetAsLastSibling();
            resultOverlay.SetActive(true);
            resultTitleText.text = playerWon
                ? "Вы победили" : $"Победа {opponent.GenitiveName}";
            resultTitleText.color = playerWon
                ? UiStyle.Player : UiStyle.Opponent;
            var playerStats = player.Statistics;
            var opponentStats = opponentParticipant.Statistics;
            resultStatsText.text =
                $"Сегменты игрока / Вольта: {player.Segments} / " +
                $"{opponentParticipant.Segments}\n" +
                $"Циклы: {match.CycleNumber} · Ячейки: {match.CellsPlayed}\n" +
                $"Ваши блефы: {playerStats.SuccessfulBluffs} · " +
                $"Точные измерения: {playerStats.CorrectMeasurements}\n" +
                $"Критических попаданий по вам: " +
                $"{playerStats.CriticalHitsTaken}\n" +
                $"Модули игрока / Вольта: {playerStats.ModulesUsed} / " +
                $"{opponentStats.ModulesUsed}";
            UiWidgets.Focus(table.RestartButton);
        }

        private void UpdateIndicators(MatchEngine match)
        {
            string stable = FormatQueueCount("Стабильных",
                match.StableRemaining, UiStyle.Player);
            string critical = FormatQueueCount("Критических",
                match.CriticalRemaining, UiStyle.Opponent);
            queueText.text = $"{stable}   ·   {critical}";
            int playerTokens = player.Measurements;
            int opponentTokens = opponentParticipant.Measurements;
            playerTokensText.text = $"Жетоны: {playerTokens}";
            opponentTokensText.text = $"Жетоны: {opponentTokens}";
            table.SetTokens(playerTokens, opponentTokens);
            table.SetSegments(player);
            table.SetSegments(opponentParticipant);
            table.SetQueue(match.CellsRemaining);
        }

        private static string FormatQueueCount(string label, int count,
            Color color)
        {
            string rgb = ColorUtility.ToHtmlStringRGB(color);
            return $"<color=#{rgb}>{label}: {count}</color>";
        }

        private static string CellName(ImpulseType cell) =>
            cell == ImpulseType.Critical ? "Критическая" : "Стабильная";
    }
}
