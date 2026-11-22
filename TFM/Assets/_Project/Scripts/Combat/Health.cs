using System;
using UnityEngine;

namespace OurLiberty.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public Vector3 origin;
        public bool isSweep;

        public DamageInfo(float amount, Vector3 origin, bool isSweep = false)
        {
            this.amount = amount;
            this.origin = origin;
            this.isSweep = isSweep;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(DamageInfo info);
    }

    // Shared by Sombra and the guards. The owner installs DamageFilter to apply block, dodge or armor.
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float max = 100f;

        public float Max => max;
        public float Current { get; private set; }
        public float Normalized => Current / max;
        public bool IsAlive => Current > 0f;

        // Returns the damage that actually lands (0 = fully avoided).
        public Func<DamageInfo, float> DamageFilter { get; set; }

        public event Action<DamageInfo, float> OnDamaged;
        public event Action OnDied;

        private void Awake() => Current = max;

        public void SetMax(float value)
        {
            max = Mathf.Max(1f, value);
            Current = max;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive)
            {
                return;
            }
            float applied = DamageFilter != null ? DamageFilter(info) : info.amount;
            if (applied <= 0f)
            {
                return;
            }
            Current = Mathf.Max(0f, Current - applied);
            OnDamaged?.Invoke(info, applied);
            if (Current <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsAlive)
            {
                Current = Mathf.Min(max, Current + amount);
            }
        }
    }
}
