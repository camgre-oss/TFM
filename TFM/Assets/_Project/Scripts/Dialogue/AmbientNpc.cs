using OurLiberty.Core;
using OurLiberty.Interaction;
using OurLiberty.Player;
using TMPro;
using UnityEngine;

namespace OurLiberty.Dialogue
{
    // Background chatter: a dark bubble over the NPC cycles lines while Sombra is close, without stopping
    // the game. [E] Listen jumps to the next line.
    public class AmbientNpc : Interactable
    {
        private const string BubbleFormat = "<mark=#1A1410E0 padding=\"16,16,10,10\"><color=#C9A45C>{0}</color>\n{1}</mark>";

        [Header("Ambient lines")]
        [SerializeField] private LocalizedText speakerName;
        [SerializeField] private LocalizedText[] lines;
        [SerializeField] private TextMeshPro bubble;
        [SerializeField, Min(0.5f)] private float hearingRadius = 4.5f;
        [SerializeField, Min(0.5f)] private float secondsPerLine = 4.5f;

        private Transform cameraTransform;
        private int lineIndex;
        private float nextLineTime;

        protected override LocalizedText DisplayName => speakerName;

        // [E] only skips to the next line, so an NPC with a single line offers no prompt.
        public override bool CanInteract => base.CanInteract && lines.Length > 1;

        protected override void Awake()
        {
            base.Awake();
            bubble.gameObject.SetActive(false);
        }

        private void OnEnable() => Localization.OnChanged += Refresh;

        protected override void OnDisable()
        {
            base.OnDisable();
            Localization.OnChanged -= Refresh;
        }

        public override void Interact(PlayerCharacter player) => ShowLine(lineIndex + 1);

        private void Update()
        {
            PlayerCharacter player = PlayerCharacter.Current;
            bool isNear = player != null && (player.transform.position - transform.position).sqrMagnitude <= hearingRadius * hearingRadius;
            if (!isNear)
            {
                bubble.gameObject.SetActive(false);
            }
            else if (!bubble.gameObject.activeSelf)
            {
                ShowLine(lineIndex);
            }
            else if (Time.time >= nextLineTime)
            {
                ShowLine(lineIndex + 1);
            }
        }

        private void LateUpdate()
        {
            if (!bubble.gameObject.activeSelf)
            {
                return;
            }
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            if (cameraTransform != null)
            {
                bubble.transform.rotation = cameraTransform.rotation;
            }
        }

        private void ShowLine(int index)
        {
            lineIndex = index % lines.Length;
            nextLineTime = Time.time + secondsPerLine;
            bubble.gameObject.SetActive(true);
            Refresh();
        }

        private void Refresh() => bubble.text = string.Format(BubbleFormat, speakerName.Value, lines[lineIndex].Value);
    }
}
