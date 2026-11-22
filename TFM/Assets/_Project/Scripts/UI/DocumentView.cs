using OurLiberty.Core;
using TMPro;
using UnityEngine;

namespace OurLiberty.UI
{
    // Full-screen sheet for optional documents. E, Space or Escape closes it.
    public class DocumentView : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI bodyLabel;

        private bool isOpen;

        public static DocumentView Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            panel.alpha = 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEnable()
        {
            input.OnMenuCancel += Close;
            input.OnMenuSubmit += Close;
        }

        private void OnDisable()
        {
            input.OnMenuCancel -= Close;
            input.OnMenuSubmit -= Close;
        }

        public void Show(LocalizedText title, LocalizedText body)
        {
            if (!Modal.TryOpen(input))
            {
                return;
            }
            isOpen = true;
            titleLabel.text = title.Value;
            bodyLabel.text = body.Value;
            panel.alpha = 1f;
        }

        private void Close()
        {
            if (isOpen)
            {
                isOpen = false;
                panel.alpha = 0f;
                Modal.Close(input);
            }
        }
    }
}
