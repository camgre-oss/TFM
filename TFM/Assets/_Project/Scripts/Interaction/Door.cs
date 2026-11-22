using System.Collections;
using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;
using UnityEngine.AI;

namespace OurLiberty.Interaction
{
    public enum DoorLock
    {
        None,
        Item,
        Mechanism
    }

    // Doors and bars with the four GDD states: open, closed, locked by a key item,
    // or tied to a mechanism (opens by itself when a flag is raised: lever, decision).
    public class Door : Interactable
    {
        private static readonly LocalizedText NeedsLabel = new LocalizedText("Locked, needs", "Cerrado, requiere");

        [Header("Door")]
        [SerializeField] private DoorLock lockType;
        [Tooltip("Optional: the item that unlocks it when the lock type is Item.")]
        [SerializeField] private ItemData key;
        [Tooltip("The key is used up when the door opens (the metal fragment breaks in the lock).")]
        [SerializeField] private bool consumesKey;
        [Tooltip("Mechanism doors open when this flag is raised.")]
        [SerializeField] private string openOnFlag;
        [Tooltip("Optional: raised when the door opens.")]
        [SerializeField] private string flagOnOpen;
        [SerializeField] private Transform leaf;
        [Tooltip("Where the leaf goes when open. By default it sinks into the floor.")]
        [SerializeField] private Vector3 openOffset = new Vector3(0f, -3f, 0f);
        [SerializeField, Min(0.05f)] private float openSeconds = 0.8f;
        [SerializeField] private LocalizedText lockedMessage;

        public bool IsOpen { get; private set; }
        public DoorLock LockType => lockType;

        // A mechanism door can only be examined, and only if it has something to say about how it opens.
        public override bool CanInteract => base.CanInteract && !IsOpen
            && (lockType != DoorLock.Mechanism || !lockedMessage.IsEmpty);

        public override string PromptText => IsMissingKey ? Compose(NeedsLabel, key.DisplayName) : base.PromptText;

        private bool IsMissingKey => lockType == DoorLock.Item && !GameSession.Instance.HasItem(key.Id);

        protected override void Start()
        {
            base.Start();
            if (IsOpen || string.IsNullOrEmpty(openOnFlag))
            {
                return;
            }
            if (GameSession.Instance.HasFlag(openOnFlag))
            {
                RestoreUsedUp();
            }
            else
            {
                GameSession.Instance.OnFlagRaised += HandleFlagRaised;
            }
        }

        private void OnDestroy()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnFlagRaised -= HandleFlagRaised;
            }
        }

        public override void Interact(PlayerCharacter player)
        {
            if (lockType == DoorLock.Mechanism || IsMissingKey)
            {
                Hud.Instance?.Notify(lockedMessage);
                AudioManager.Play(Sfx.Lever, transform.position, 0.6f);
                return;
            }
            if (lockType == DoorLock.Item && consumesKey)
            {
                GameSession.Instance.RemoveItem(key.Id);
            }
            Open();
        }

        private void HandleFlagRaised(string flag)
        {
            if (flag == openOnFlag)
            {
                Open();
            }
        }

        private void Open()
        {
            if (IsOpen)
            {
                return;
            }
            IsOpen = true;
            MarkUsedUp();
            GameSession.Instance.RaiseFlag(flagOnOpen);
            AudioManager.Play(Sfx.Door, transform.position);
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(SlideOpen());
            }
            else
            {
                RestoreUsedUp();
            }
        }

        protected override void RestoreUsedUp()
        {
            IsOpen = true;
            leaf.localPosition += openOffset;
            SetBlocking(false);
        }

        private IEnumerator SlideOpen()
        {
            Vector3 closed = leaf.localPosition;
            for (float elapsed = 0f; elapsed < openSeconds; elapsed += Time.deltaTime)
            {
                leaf.localPosition = closed + openOffset * Mathf.SmoothStep(0f, 1f, elapsed / openSeconds);
                yield return null;
            }
            leaf.localPosition = closed + openOffset;
            SetBlocking(false);
        }

        private void SetBlocking(bool isBlocking)
        {
            foreach (Collider leafCollider in leaf.GetComponentsInChildren<Collider>())
            {
                leafCollider.enabled = isBlocking;
            }
            if (leaf.TryGetComponent(out NavMeshObstacle obstacle))
            {
                obstacle.enabled = isBlocking;
            }
        }
    }
}
