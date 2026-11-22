using UnityEngine;

namespace OurLiberty.Player
{
    // Tuning for Sombra. The GDD leaves these numbers open: they are starting values to adjust after playtests.
    [CreateAssetMenu(fileName = "PlayerStats_Sombra", menuName = "Our Liberty/Player Stats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float postHitInvulnerability = 0.5f;
        [SerializeField, Min(0f)] private float staggerSeconds = 0.3f;
        [SerializeField, Min(0f)] private float knockbackSpeed = 4f;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(0f)] private float sprintSpeed = 5.6f;
        [SerializeField, Min(0f)] private float acceleration = 30f;
        [Tooltip("Depth (W/S) speed while a fight is on: keeps combat readable from the side without locking the axis.")]
        [SerializeField, Range(0f, 1f)] private float combatDepthFactor = 0.6f;

        [Header("Attack combo (left click)")]
        [Tooltip("Two full combos drop a basic guard (60 HP), which leaves him time to swing back.")]
        [SerializeField] private float[] comboDamage = { 10f, 10f, 18f };
        [SerializeField, Min(0f)] private float attackWindup = 0.08f;
        [SerializeField, Min(0f)] private float attackRecovery = 0.24f;
        [SerializeField, Min(0f)] private float comboWindow = 0.45f;
        [SerializeField, Min(0f)] private float attackReach = 0.9f;
        [Tooltip("Deep on Z so guards slightly in front or behind still get hit.")]
        [SerializeField] private Vector3 attackBox = new Vector3(1.6f, 1.5f, 2.2f);
        [SerializeField, Min(0f)] private float attackStepSpeed = 2.5f;
        [SerializeField, Min(0f)] private float hitstop = 0.04f;

        [Header("Block (right click)")]
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.8f;
        [SerializeField, Range(0f, 1f)] private float blockMoveFactor = 0.35f;

        [Header("Sweep (Q)")]
        [SerializeField, Min(0f)] private float sweepDamage = 8f;
        [SerializeField, Min(0f)] private float sweepCooldown = 4f;
        [SerializeField, Min(0.05f)] private float sweepSeconds = 0.35f;
        [SerializeField] private Vector3 sweepBox = new Vector3(3.2f, 0.9f, 2.4f);

        [Header("Dodge (Alt)")]
        [SerializeField, Min(0f)] private float dodgeDistance = 3.5f;
        [SerializeField, Min(0.05f)] private float dodgeSeconds = 0.25f;
        [SerializeField, Min(0f)] private float dodgeInvulnerability = 0.25f;
        [SerializeField, Min(0f)] private float dodgeCooldown = 0.5f;

        [Header("Bandage (R)")]
        [SerializeField, Min(0f)] private float bandageHeal = 40f;
        [SerializeField, Min(0f)] private float bandageSeconds = 0.6f;

        public float MaxHealth => maxHealth;
        public float PostHitInvulnerability => postHitInvulnerability;
        public float StaggerSeconds => staggerSeconds;
        public float KnockbackSpeed => knockbackSpeed;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float Acceleration => acceleration;
        public float CombatDepthFactor => combatDepthFactor;
        public float[] ComboDamage => comboDamage;
        public float AttackWindup => attackWindup;
        public float AttackRecovery => attackRecovery;
        public float ComboWindow => comboWindow;
        public float AttackReach => attackReach;
        public Vector3 AttackBox => attackBox;
        public float AttackStepSpeed => attackStepSpeed;
        public float Hitstop => hitstop;
        public float BlockReduction => blockReduction;
        public float BlockMoveFactor => blockMoveFactor;
        public float SweepDamage => sweepDamage;
        public float SweepCooldown => sweepCooldown;
        public float SweepSeconds => sweepSeconds;
        public Vector3 SweepBox => sweepBox;
        public float DodgeDistance => dodgeDistance;
        public float DodgeSeconds => dodgeSeconds;
        public float DodgeInvulnerability => dodgeInvulnerability;
        public float DodgeCooldown => dodgeCooldown;
        public float BandageHeal => bandageHeal;
        public float BandageSeconds => bandageSeconds;
    }
}
