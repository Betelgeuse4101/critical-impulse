using System;
using System.Collections.Generic;
using CriticalImpulse.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal sealed class ExperimentOptions
    {
        private static readonly (string Name,
            Func<System.Random, int, IOpponent> Create)[] DifficultyOptions =
        {
            ("Рассеянный", (random, chance) => new DistractedVolt(random, chance)),
            ("Расчётливый", (random, _) => new CalculatingVolt(random)),
            ("Одержимый", (random, _) => new ObsessedVolt(random))
        };
        private static readonly int[] VolumeLevels = { 70, 35, 0, 100 };

        private readonly Button[] difficulties =
            new Button[DifficultyOptions.Length];
        private readonly Button[] moduleChoices;
        private readonly HashSet<ModuleId> enabled = new HashSet<ModuleId>();
        private readonly GameObject modal;
        private readonly Button setupButton;
        private readonly Button volumeButton;
        private readonly Button allButton;
        private readonly Selectable[] menuControls;
        private readonly bool[] previousInteractable;
        private int difficultyIndex;
        private int volumeIndex;

        public ExperimentOptions(MainMenuView menu, Font font, GameAudio sound)
        {
            var root = menu.transform;
            UiWidgets.Label(root, font, "DifficultyLabel",
                "Сложность Вольта", 440, 249, 720, 31, 22,
                TextAnchor.MiddleLeft);
            const float spacing = 12f;
            float width = (720f - (difficulties.Length - 1) * spacing)
                / difficulties.Length;
            for (int i = 0; i < difficulties.Length; i++)
            {
                int choice = i;
                var button = UiWidgets.Button(root, font, $"Difficulty{i}",
                    DifficultyOptions[i].Name, 440 + (width + spacing) * i,
                    286, width, 54, 24);
                button.onClick.AddListener(() => SelectDifficulty(choice));
                difficulties[i] = button;
            }
            SelectDifficulty(0);
            UiStyle.SetSelected(menu.StartButton, true, UiStyle.Player);

            setupButton = UiWidgets.Button(root, font, "ProtocolSettings",
                string.Empty, 440, 460, 350, 54, 24);
            setupButton.onClick.AddListener(Open);
            volumeButton = UiWidgets.Button(root, font, "SoundVolume",
                string.Empty, 440, 539, 350, 44, 21);
            volumeButton.onClick.AddListener(() =>
            {
                volumeIndex = (volumeIndex + 1) % VolumeLevels.Length;
                SetVolume(sound);
            });
            SetVolume(sound);

            var controls = new List<Selectable>(difficulties)
            {
                menu.StartButton, setupButton, menu.RulesButton,
                volumeButton, menu.KeyboardHintsToggle, menu.QuitButton
            };
            menuControls = controls.ToArray();
            previousInteractable = new bool[menuControls.Length];
            var overlay = UiWidgets.Image(root, "ProtocolOverlay",
                0, 0, 1600, 900, new Color(0.01f, 0.03f, 0.06f, 0.94f));
            overlay.raycastTarget = true;
            modal = overlay.gameObject;
            var card = UiWidgets.Image(overlay.transform, "ProtocolCard",
                350, 160, 900, 580, UiStyle.Background).transform;
            UiWidgets.Label(card, font, "ProtocolTitle",
                "Протокол эксперимента", 40, 24, 820, 52, 33);
            UiWidgets.Label(card, font, "ProtocolInstruction",
                "Выберите приборы, доступные обоим участникам.",
                40, 78, 820, 38, 21);

            moduleChoices = new Button[ModuleCatalog.All.Count];
            int rows = Math.Max(1, (moduleChoices.Length + 1) / 2);
            float rowHeight = Math.Min(68f, 340f / rows);
            float buttonHeight = rowHeight * (51f / 68f);
            int labelSize = Math.Min(21, Mathf.FloorToInt(buttonHeight * 0.48f));
            for (int i = 0; i < moduleChoices.Length; i++)
            {
                ModuleId module = ModuleCatalog.All[i];
                float x = 68 + (i % 2) * 396;
                float y = 135 + (i / 2) * rowHeight;
                var button = UiWidgets.Button(card, font, $"Protocol{module}",
                    ModuleCatalog.Get(module).Name, x, y, 368,
                    buttonHeight, labelSize);
                button.onClick.AddListener(() => ToggleModule(module));
                moduleChoices[i] = button;
            }

            allButton = UiWidgets.Button(card, font, "ProtocolAll",
                "Полный набор", 68, 495, 368, 52);
            allButton.onClick.AddListener(EnableAll);
            var done = UiWidgets.Button(card, font, "ProtocolDone",
                "Готово", 464, 495, 368, 52);
            done.onClick.AddListener(Close);
            EnableAll();
            modal.SetActive(false);
        }

        public bool IsOpen => modal.activeSelf;
        public string DifficultyName => DifficultyOptions[difficultyIndex].Name;

        public bool HandleFocus(Transform menu) =>
            ExperimentInput.HandleFocus(IsOpen ? modal.transform : menu,
                IsOpen ? null : menuControls);

        public IOpponent CreateOpponent(System.Random random, int chance) =>
            DifficultyOptions[difficultyIndex].Create(random, chance);

        public IReadOnlyList<ModuleId> EnabledModules()
        {
            var modules = new List<ModuleId>(enabled.Count);
            foreach (ModuleId module in ModuleCatalog.All)
                if (enabled.Contains(module)) modules.Add(module);
            return modules;
        }

        public void Close()
        {
            if (!IsOpen) return;

            modal.SetActive(false);
            for (int i = 0; i < menuControls.Length; i++)
                menuControls[i].interactable = previousInteractable[i];
            UiWidgets.Focus(setupButton);
        }

        private void Open()
        {
            for (int i = 0; i < menuControls.Length; i++)
            {
                previousInteractable[i] = menuControls[i].interactable;
                menuControls[i].interactable = false;
            }

            modal.transform.SetAsLastSibling();
            modal.SetActive(true);
            UiWidgets.Focus(allButton);
        }

        private void SetVolume(GameAudio sound)
        {
            int volume = VolumeLevels[volumeIndex];
            sound.Volume = volume / 100f;
            volumeButton.GetComponentInChildren<Text>(true).text =
                $"Громкость: {volume}%";
        }

        private void SelectDifficulty(int choice)
        {
            difficultyIndex = choice;
            for (int i = 0; i < difficulties.Length; i++)
                UiStyle.SetSelected(difficulties[i], i == choice,
                    UiStyle.Player);
        }

        private void ToggleModule(ModuleId module)
        {
            if (!enabled.Remove(module)) enabled.Add(module);
            RefreshProtocol();
        }

        private void EnableAll()
        {
            foreach (ModuleId module in ModuleCatalog.All)
                enabled.Add(module);
            RefreshProtocol();
        }

        private void RefreshProtocol()
        {
            for (int i = 0; i < moduleChoices.Length; i++)
            {
                var module = ModuleCatalog.All[i];
                var button = moduleChoices[i];
                bool selected = enabled.Contains(module);
                UiStyle.SetSelected(button, selected, UiStyle.Player);
                string name = ModuleCatalog.Get(module).Name;
                button.GetComponentInChildren<Text>(true).text =
                    $"{name} — {(selected ? "да" : "нет")}";
            }

            string count = enabled.Count == ModuleCatalog.All.Count
                ? "полный набор" : $"{enabled.Count}/{ModuleCatalog.All.Count}";
            setupButton.GetComponentInChildren<Text>(true).text =
                $"Протокол: {count}";
        }
    }
}
