using System.Collections;
using OurLiberty.Core;
using OurLiberty.Player;
using UnityEngine;

namespace OurLiberty.Interaction
{
    // Base of every world interactable: prompt text, glow when focused or scanned, an optional flag that
    // gates it, and a persistent id so a checkpoint restores what was already used.
    public abstract class Interactable : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [Header("Interaction")]
        [Tooltip("Unique per scene. Raised as a flag once the interaction is used up. Empty = repeatable.")]
        [SerializeField] private string persistentId;
        [SerializeField] private LocalizedText verb = new LocalizedText("Interact", "Interactuar");
        [Tooltip("Optional: shown after the verb (\"Pick up: Block keys\").")]
        [SerializeField] private LocalizedText displayName;
        [Tooltip("Optional: where the floating prompt points. Defaults to this transform.")]
        [SerializeField] private Transform promptAnchor;
        [Tooltip("Optional: not interactable until this flag is raised.")]
        [SerializeField] private string requiredFlag;

        [Header("Highlight")]
        [SerializeField] private Renderer[] highlightRenderers;
        [SerializeField] private Color highlightColor = new Color(1f, 0.8f, 0.4f);

        private MaterialPropertyBlock propertyBlock;
        private Color[] baseColors;
        private Coroutine highlightRoutine;
        private bool isFocused;
        private float revealEnd;

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public virtual string PromptText => Compose(verb, DisplayName);

        public virtual bool CanInteract => gameObject.activeInHierarchy && !IsUsedUp
            && (string.IsNullOrEmpty(requiredFlag) || GameSession.Instance.HasFlag(requiredFlag));

        protected virtual LocalizedText DisplayName => displayName;
        protected bool IsUsedUp => GameSession.Instance.HasFlag(persistentId);

        protected virtual void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            baseColors = new Color[highlightRenderers.Length];
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                Material material = highlightRenderers[i].sharedMaterial;
                baseColors[i] = material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
            }
        }

        protected virtual void Start()
        {
            if (IsUsedUp)
            {
                RestoreUsedUp();
            }
        }

        public abstract void Interact(PlayerCharacter player);

        public void SetFocused(bool focused)
        {
            isFocused = focused;
            StartHighlight();
        }

        public void Reveal(float seconds)
        {
            if (CanInteract)
            {
                revealEnd = Time.time + seconds;
                StartHighlight();
            }
        }

        // Applies the "already used" look when a checkpoint is loaded (opened door, taken item).
        protected virtual void RestoreUsedUp() { }

        protected void MarkUsedUp() => GameSession.Instance.RaiseFlag(persistentId);

        protected static string Compose(LocalizedText action, LocalizedText target)
        {
            return target.IsEmpty ? action.Value : $"{action.Value}: <b>{target.Value}</b>";
        }

        private void StartHighlight()
        {
            if (highlightRoutine == null && gameObject.activeInHierarchy)
            {
                highlightRoutine = StartCoroutine(HighlightRoutine());
            }
        }

        private IEnumerator HighlightRoutine()
        {
            while (isFocused || Time.time < revealEnd)
            {
                ApplyHighlight(isFocused ? 0.55f : 0.35f + 0.25f * Mathf.Sin(Time.time * 7f));
                yield return null;
            }
            ApplyHighlight(0f);
            highlightRoutine = null;
        }

        protected virtual void OnDisable()
        {
            highlightRoutine = null;
            isFocused = false;
        }

        // Sprites glow through the lit-sprite flash; graybox meshes brighten their base color.
        private void ApplyHighlight(float strength)
        {
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                Renderer target = highlightRenderers[i];
                target.GetPropertyBlock(propertyBlock);
                if (target.sharedMaterial.HasProperty(FlashAmountId))
                {
                    propertyBlock.SetColor(FlashColorId, highlightColor);
                    propertyBlock.SetFloat(FlashAmountId, strength * 0.6f);
                }
                else
                {
                    propertyBlock.SetColor(BaseColorId, Color.Lerp(baseColors[i], highlightColor * 1.6f, strength));
                }
                target.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
