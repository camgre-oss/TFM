using UnityEngine;

namespace OurLiberty.Combat
{
    // Small camera-facing bar over a guard. It appears when the guard is hurt and hides again after a few
    // seconds, so every hit visibly takes something away without cluttering exploration.
    public class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private Transform bar;
        [SerializeField] private Transform fill;
        [SerializeField, Min(0f)] private float visibleSeconds = 4f;

        private Transform cameraTransform;
        private float fullWidth;
        private float hideTime;

        private void Awake()
        {
            fullWidth = fill.localScale.x;
            bar.gameObject.SetActive(false);
        }

        private void OnEnable() => health.OnDamaged += HandleDamaged;
        private void OnDisable() => health.OnDamaged -= HandleDamaged;

        private void HandleDamaged(DamageInfo info, float applied)
        {
            hideTime = Time.time + (health.IsAlive ? visibleSeconds : 0.5f);
            bar.gameObject.SetActive(true);
            // Left-anchored: shrink the fill and slide it so its left edge stays in place.
            float width = fullWidth * health.Normalized;
            fill.localScale = new Vector3(Mathf.Max(0.0001f, width), fill.localScale.y, 1f);
            fill.localPosition = new Vector3((width - fullWidth) * 0.5f, 0f, fill.localPosition.z);
        }

        private void LateUpdate()
        {
            if (!bar.gameObject.activeSelf)
            {
                return;
            }
            if (Time.time >= hideTime)
            {
                bar.gameObject.SetActive(false);
                return;
            }
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            if (cameraTransform != null)
            {
                bar.rotation = cameraTransform.rotation;
            }
        }
    }
}
