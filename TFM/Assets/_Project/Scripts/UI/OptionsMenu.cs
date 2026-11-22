using System;
using System.Collections.Generic;
using System.Text;
using OurLiberty.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    [Serializable]
    public class ControlRow
    {
        [Tooltip("Map/Action in the input asset, e.g. Gameplay/Attack.")]
        public string actionPath;
        public LocalizedText label;
        [Tooltip("Optional: shown instead of the binding (composites such as W A S D).")]
        public string keysOverride;
    }

    // Options shared by the main menu and the pause menu: volumes, accessibility (camera shake, subtitle box),
    // language, graphics quality and a read-only controls page.
    public class OptionsMenu : MonoBehaviour
    {
        [Tooltip("In Setting order: master, music, effects, dialogue, camera shake, subtitle box.")]
        [SerializeField] private Slider[] sliders;
        [SerializeField] private Button englishButton;
        [SerializeField] private Button spanishButton;
        [SerializeField] private Button lowQualityButton;
        [SerializeField] private Button highQualityButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button backButton;

        [Header("Controls page")]
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject settingsPage;
        [SerializeField] private GameObject controlsPage;
        [SerializeField] private Button controlsBackButton;
        [SerializeField] private TextMeshProUGUI actionsColumn;
        [SerializeField] private TextMeshProUGUI keysColumn;
        [SerializeField] private List<ControlRow> controls = new List<ControlRow>();

        public event Action OnClosed;

        private void Awake()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                var setting = (Setting)i;
                sliders[i].onValueChanged.AddListener(value => GameSettings.Set(setting, value));
            }
            englishButton.onClick.AddListener(() => SetLanguage(Language.English));
            spanishButton.onClick.AddListener(() => SetLanguage(Language.Spanish));
            lowQualityButton.onClick.AddListener(() => SetQuality(0));
            highQualityButton.onClick.AddListener(() => SetQuality(QualitySettings.names.Length - 1));
            controlsButton.onClick.AddListener(() => ShowControls(true));
            controlsBackButton.onClick.AddListener(Back);
            backButton.onClick.AddListener(Back);
        }

        private void OnEnable()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                sliders[i].SetValueWithoutNotify(GameSettings.Get((Setting)i));
            }
            ShowControls(false);
            RefreshButtons();
        }

        // Steps out of the controls page first, then out of the options.
        public void Back()
        {
            if (controlsPage.activeSelf)
            {
                ShowControls(false);
                return;
            }
            gameObject.SetActive(false);
            OnClosed?.Invoke();
        }

        private void ShowControls(bool isShown)
        {
            settingsPage.SetActive(!isShown);
            controlsPage.SetActive(isShown);
            if (!isShown)
            {
                backButton.Select();
                return;
            }
            // Keys are read from the input asset, so a future rebinding screen updates this list for free.
            var actions = new StringBuilder();
            var keys = new StringBuilder();
            foreach (ControlRow row in controls)
            {
                actions.AppendLine(row.label.Value);
                InputAction action = input.Actions.FindAction(row.actionPath, true);
                keys.AppendLine(string.IsNullOrEmpty(row.keysOverride) ? action.GetBindingDisplayString() : row.keysOverride);
            }
            actionsColumn.text = actions.ToString();
            keysColumn.text = keys.ToString();
            controlsBackButton.Select();
        }

        private void SetLanguage(Language language)
        {
            Localization.Current = language;
            RefreshButtons();
        }

        private void SetQuality(int level)
        {
            GameSettings.Quality = level;
            RefreshButtons();
        }

        // The active choice is the disabled (dimmed) button of each pair.
        private void RefreshButtons()
        {
            bool isSpanish = Localization.Current == Language.Spanish;
            englishButton.interactable = isSpanish;
            spanishButton.interactable = !isSpanish;
            bool isLow = GameSettings.Quality == 0;
            lowQualityButton.interactable = !isLow;
            highQualityButton.interactable = isLow;
        }
    }
}
