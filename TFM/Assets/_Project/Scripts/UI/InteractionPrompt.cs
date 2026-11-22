using OurLiberty.Interaction;
using TMPro;
using UnityEngine;

namespace OurLiberty.UI
{
    // Floating prompt in the style of ANNO: Mutationem: a dot on the object, a diagonal leader line and a
    // tag with the key and the action ("[E] Pick up: Block keys").
    public class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private RectTransform dot;
        [SerializeField] private RectTransform line;
        [SerializeField] private RectTransform tagPanel;
        [SerializeField] private TextMeshProUGUI tagLabel;
        [SerializeField] private Vector2 tagOffset = new Vector2(90f, 70f);
        [SerializeField, Min(40f)] private float minTagWidth = 140f;

        private IInteractable target;
        private Camera mainCamera;
        private string shownText;

        public static InteractionPrompt Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            root.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Pass null to hide.
        public void Show(IInteractable interactable)
        {
            target = interactable;
            root.gameObject.SetActive(target != null);
            if (target == null)
            {
                return;
            }
            string text = target.PromptText;
            if (text != shownText)
            {
                shownText = text;
                tagLabel.text = $"<color=#8E3B32><b>[E]</b></color> {text}";
                float width = Mathf.Max(minTagWidth, tagLabel.GetPreferredValues(tagLabel.text).x + 40f);
                tagPanel.sizeDelta = new Vector2(width, tagPanel.sizeDelta.y);
            }
            Place();
        }

        private void LateUpdate()
        {
            if (target != null)
            {
                Place();
            }
        }

        private void Place()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            Vector3 screen = mainCamera.WorldToScreenPoint(target.PromptAnchor.position);
            // The canvas is a screen-space overlay, so world positions of its children are screen pixels.
            float canvasScale = root.lossyScale.x;
            Vector2 from = screen;
            Vector2 to = from + tagOffset * canvasScale;
            dot.position = from;
            tagPanel.position = to;
            line.position = from;
            Vector2 delta = (to - from) / canvasScale;
            line.sizeDelta = new Vector2(delta.magnitude, line.sizeDelta.y);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }
}
