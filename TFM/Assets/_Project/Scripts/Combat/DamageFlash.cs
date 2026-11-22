using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Combat
{
    // Hit feedback on a character: white flash and a floating number when damaged,
    // plus the pulsing warning tint guards show while winding up an attack.
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private CharacterSprite sprite;
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.12f;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.5f, 0.1f);
        [SerializeField] private Color numberColor = new Color(1f, 0.93f, 0.8f);
        [SerializeField] private float numberHeight = 1.7f;

        private float flashEnd;
        private bool isTelegraphing;
        private bool isTinted;

        private void OnEnable() => health.OnDamaged += HandleDamaged;
        private void OnDisable() => health.OnDamaged -= HandleDamaged;

        public void SetTelegraph(bool isActive) => isTelegraphing = isActive;

        private void HandleDamaged(DamageInfo info, float applied)
        {
            flashEnd = Time.unscaledTime + flashSeconds;
            CombatFx.Instance?.ShowNumber(transform.position + Vector3.up * numberHeight, applied, numberColor);
        }

        // Unscaled time keeps the flash visible through the hitstop it usually coincides with.
        private void Update()
        {
            if (Time.unscaledTime < flashEnd)
            {
                sprite.SetFlash(Color.white, 1f);
                isTinted = true;
            }
            else if (isTelegraphing)
            {
                sprite.SetFlash(telegraphColor, 0.35f + 0.3f * Mathf.Sin(Time.time * 28f));
                isTinted = true;
            }
            else if (isTinted)
            {
                sprite.SetFlash(Color.white, 0f);
                isTinted = false;
            }
        }
    }
}
