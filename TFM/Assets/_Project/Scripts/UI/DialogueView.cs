using OurLiberty.Core;
using OurLiberty.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    // Aged-paper dialogue box: speaker name in their colour, the line, and up to four options laid out on a
    // cross that mirrors the keys (W up, S down, A left, D right). The box opacity is an accessibility option.
    public class DialogueView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI speakerLabel;
        [SerializeField] private TextMeshProUGUI bodyLabel;
        [SerializeField] private GameObject continueHint;
        [Tooltip("Indexed by DialogueDirection: Up, Down, Left, Right.")]
        [SerializeField] private GameObject[] optionSlots = new GameObject[4];
        [SerializeField] private TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[4];

        private void Awake() => SetVisible(false);

        private void OnEnable()
        {
            GameSettings.OnChanged += ApplyOpacity;
            ApplyOpacity();
        }

        private void OnDisable() => GameSettings.OnChanged -= ApplyOpacity;

        public void SetVisible(bool isVisible)
        {
            panel.alpha = isVisible ? 1f : 0f;
            HideOptions();
        }

        public void ShowLine(DialogueLine line)
        {
            HideOptions();
            speakerLabel.text = line.speaker.Value;
            speakerLabel.color = line.speakerColor;
            bodyLabel.text = line.text.Value;
            bodyLabel.maxVisibleCharacters = 0;
            bodyLabel.ForceMeshUpdate();
        }

        // Typewriter step. Returns false once the whole line is visible.
        public bool RevealCharacters(int count)
        {
            bodyLabel.maxVisibleCharacters = count;
            return count < bodyLabel.textInfo.characterCount;
        }

        public void ShowOptions(DialogueLine line)
        {
            bodyLabel.maxVisibleCharacters = int.MaxValue;
            continueHint.SetActive(line.options.Count == 0);
            foreach (DialogueOption option in line.options)
            {
                int slot = (int)option.direction;
                optionSlots[slot].SetActive(true);
                optionLabels[slot].text = option.text.Value;
            }
        }

        private void HideOptions()
        {
            continueHint.SetActive(false);
            foreach (GameObject slot in optionSlots)
            {
                slot.SetActive(false);
            }
        }

        private void ApplyOpacity()
        {
            Color color = background.color;
            color.a = GameSettings.Get(Setting.SubtitleOpacity);
            background.color = color;
        }
    }
}
