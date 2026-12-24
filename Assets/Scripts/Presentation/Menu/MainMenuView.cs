using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button closeRulesButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject rulesPanel;
        [SerializeField] private Text noticeText;
        [SerializeField] private Toggle keyboardHintsToggle;
        [SerializeField] private GameObject keyboardHints;

        private Selectable[] controls;
        private bool[] controlAvailability;

        public Button StartButton => startButton;
        internal Button RulesButton => rulesButton;
        internal Button QuitButton => quitButton;
        public Toggle KeyboardHintsToggle => keyboardHintsToggle;
        public bool RulesOpen => rulesPanel.activeSelf;

        private void Awake()
        {
            rulesButton.onClick.AddListener(OpenRules);
            closeRulesButton.onClick.AddListener(CloseRules);
            quitButton.onClick.AddListener(Quit);
            keyboardHintsToggle.onValueChanged.AddListener(
                keyboardHints.SetActive);
            keyboardHints.SetActive(keyboardHintsToggle.isOn);
        }

        public void Show()
        {
            CloseRules();
            noticeText.text = string.Empty;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            CloseRules();
            noticeText.text = string.Empty;
            gameObject.SetActive(false);
        }

        public bool HandleRulesKeyboard()
        {
            if (!RulesOpen) return false;
            if (ExperimentInput.CancelPressed) CloseRules();
            else ExperimentInput.HandleFocus(rulesPanel.transform);
            return true;
        }

        private void OpenRules()
        {
            controls = GetComponentsInChildren<Selectable>();
            controlAvailability = new bool[controls.Length];
            for (int i = 0; i < controls.Length; i++)
            {
                controlAvailability[i] = controls[i].interactable;
                controls[i].interactable = false;
            }

            rulesPanel.transform.SetAsLastSibling();
            rulesPanel.SetActive(true);
            UiWidgets.Focus(closeRulesButton);
        }

        private void CloseRules()
        {
            if (!RulesOpen) return;
            rulesPanel.SetActive(false);
            if (controls == null) return;
            for (int i = 0; i < controls.Length; i++)
                controls[i].interactable = controlAvailability[i];
            controls = null;
            UiWidgets.Focus(rulesButton);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            noticeText.text = "В редакторе завершите игру кнопкой Play.";
#elif UNITY_WEBGL
            noticeText.text = "Чтобы выйти, закройте вкладку браузера.";
#else
            Application.Quit();
#endif
        }
    }
}
