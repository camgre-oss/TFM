using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    // Minimal HUD. Always on: health, bandages and the current objective (top right). Sweep cooldown appears
    // with the weapon. Notifications, zone names, the hit vignette and the scan distance only show when needed.
    public class Hud : MonoBehaviour
    {
        private const float FadeSpeed = 4f;

        [Header("Always visible")]
        [SerializeField] private CanvasGroup root;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image healthTrail;
        [SerializeField] private TextMeshProUGUI healthLabel;
        [SerializeField] private TextMeshProUGUI bandageLabel;
        [SerializeField] private CanvasGroup objectiveGroup;
        [SerializeField] private TextMeshProUGUI objectiveLabel;

        [Header("Combat")]
        [SerializeField] private CanvasGroup sweepGroup;
        [SerializeField] private Image sweepFill;
        [SerializeField] private CanvasGroup damageVignette;

        [Header("Contextual")]
        [SerializeField] private CanvasGroup notificationGroup;
        [SerializeField] private TextMeshProUGUI notificationLabel;
        [SerializeField] private CanvasGroup zoneGroup;
        [SerializeField] private TextMeshProUGUI zoneLabel;
        [SerializeField] private RectTransform distanceMarker;
        [SerializeField] private TextMeshProUGUI distanceLabel;

        private Camera mainCamera;
        private Health playerHealth;
        private LocalizedText objective;
        private float objectivePulseEnd;
        private float notificationEnd;
        private float zoneEnd;
        private float distanceEnd;
        private float trail = 1f;
        private int shownHealth = -1;

        public static Hud Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            objectiveGroup.alpha = 0f;
            notificationGroup.alpha = 0f;
            zoneGroup.alpha = 0f;
            damageVignette.alpha = 0f;
            sweepGroup.alpha = 0f;
            distanceMarker.gameObject.SetActive(false);
        }

        private void Start()
        {
            playerHealth = PlayerCharacter.Current.Health;
            playerHealth.OnDamaged += HandlePlayerDamaged;
            GameSession.Instance.OnInventoryChanged += RefreshBandages;
            Localization.OnChanged += RefreshObjective;
            RefreshBandages();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Localization.OnChanged -= RefreshObjective;
            if (playerHealth != null)
            {
                playerHealth.OnDamaged -= HandlePlayerDamaged;
            }
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnInventoryChanged -= RefreshBandages;
            }
        }

        // Hidden during conversations so only the dialogue box is on screen.
        public void SetVisible(bool isVisible) => root.alpha = isVisible ? 1f : 0f;

        // Stays on screen until it changes; an empty text hides the panel. A change pulses it.
        public void SetObjective(LocalizedText text)
        {
            objective = text;
            objectiveGroup.alpha = text.IsEmpty ? 0f : 1f;
            objectivePulseEnd = Time.unscaledTime + 1.2f;
            RefreshObjective();
        }

        public void Notify(LocalizedText text, float seconds = 3f)
        {
            notificationLabel.text = text.Value;
            notificationEnd = Time.unscaledTime + seconds;
        }

        public void ShowZoneName(LocalizedText text)
        {
            zoneLabel.text = text.Value;
            zoneEnd = Time.unscaledTime + 2.5f;
        }

        public void ShowObjectiveDistance(float seconds) => distanceEnd = Time.unscaledTime + seconds;

        private void Update()
        {
            float now = Time.unscaledTime;
            float step = Time.unscaledDeltaTime * FadeSpeed;
            notificationGroup.alpha = Mathf.MoveTowards(notificationGroup.alpha, now < notificationEnd ? 1f : 0f, step);
            zoneGroup.alpha = Mathf.MoveTowards(zoneGroup.alpha, now < zoneEnd ? 1f : 0f, step);
            damageVignette.alpha = Mathf.MoveTowards(damageVignette.alpha, 0f, Time.unscaledDeltaTime * 2f);

            float pulse = now < objectivePulseEnd ? Mathf.Sin((objectivePulseEnd - now) / 1.2f * Mathf.PI) : 0f;
            objectiveGroup.transform.localScale = Vector3.one * (1f + 0.07f * pulse);

            UpdateHealth();
            UpdateSweep();
            UpdateDistanceMarker();
        }

        private void UpdateHealth()
        {
            float normalized = playerHealth.Normalized;
            healthFill.fillAmount = normalized;
            // The trail lags behind the bar so the chunk just lost stays visible for a moment.
            trail = trail < normalized ? normalized : Mathf.MoveTowards(trail, normalized, Time.deltaTime * 0.5f);
            healthTrail.fillAmount = trail;
            int current = Mathf.CeilToInt(playerHealth.Current);
            if (current != shownHealth)
            {
                shownHealth = current;
                healthLabel.SetText("{0} / {1}", current, Mathf.CeilToInt(playerHealth.Max));
            }
        }

        private void UpdateSweep()
        {
            PlayerCharacter player = PlayerCharacter.Current;
            bool isArmed = player.States.IsArmed;
            sweepGroup.alpha = isArmed ? 1f : 0f;
            if (isArmed)
            {
                float readiness = player.Combat.SweepReadiness;
                sweepFill.fillAmount = readiness;
                sweepFill.color = readiness >= 1f ? new Color(0.79f, 0.64f, 0.36f) : new Color(0.45f, 0.4f, 0.33f);
            }
        }

        private void UpdateDistanceMarker()
        {
            Transform target = LevelFlowController.Instance != null ? LevelFlowController.Instance.CurrentTarget : null;
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            bool isShown = Time.unscaledTime < distanceEnd && target != null && mainCamera != null;
            Vector3 screen = isShown ? mainCamera.WorldToScreenPoint(target.position + Vector3.up * 1.5f) : Vector3.zero;
            isShown &= screen.z > 0f;
            distanceMarker.gameObject.SetActive(isShown);
            if (!isShown)
            {
                return;
            }
            // Clamped to the screen edge, so it also works as an arrow toward an off-screen objective.
            screen.x = Mathf.Clamp(screen.x, 70f, Screen.width - 70f);
            screen.y = Mathf.Clamp(screen.y, 70f, Screen.height - 70f);
            distanceMarker.position = screen;
            distanceLabel.SetText("{0} m", Mathf.RoundToInt(Vector3.Distance(PlayerCharacter.Current.transform.position, target.position)));
        }

        private void HandlePlayerDamaged(DamageInfo info, float applied)
        {
            damageVignette.alpha = Mathf.Max(damageVignette.alpha, Mathf.Lerp(0.35f, 0.85f, applied / 25f));
        }

        private void RefreshBandages() => bandageLabel.SetText("x{0}", GameSession.Instance.State.bandages);

        private void RefreshObjective() => objectiveLabel.text = objective.Value;
    }
}
