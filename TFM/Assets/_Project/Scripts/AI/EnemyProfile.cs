using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.AI
{
    public enum SweepResistance
    {
        Low,
        High
    }

    // GDD values: basic guard 60 HP / 20 damage / slower than Sombra's run / low sweep resistance;
    // exit warden 120 HP / 25 damage / medium speed / high sweep resistance. The rest is a tuning start point.
    [CreateAssetMenu(fileName = "Enemy_", menuName = "Our Liberty/Enemy Profile")]
    public class EnemyProfile : ScriptableObject
    {
        [SerializeField] private LocalizedText displayName;

        [Header("Stats")]
        [SerializeField, Min(1f)] private float maxHealth = 60f;
        [SerializeField, Min(0f)] private float damage = 20f;
        [Tooltip("Fraction of every hit ignored.")]
        [SerializeField, Range(0f, 0.9f)] private float armor;
        [Tooltip("Low: a sweep knocks the guard down and hits interrupt his attacks. High: neither.")]
        [SerializeField] private SweepResistance sweepResistance = SweepResistance.Low;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float patrolSpeed = 1.6f;
        [SerializeField, Min(0f)] private float chaseSpeed = 4.2f;
        [SerializeField, Min(0f)] private float patrolWait = 1.5f;

        [Header("Perception")]
        [SerializeField, Min(0f)] private float visionRange = 8f;
        [SerializeField, Range(1f, 180f)] private float visionHalfAngle = 55f;
        [Tooltip("Inside this distance Sombra is noticed from any direction.")]
        [SerializeField, Min(0f)] private float closeDetectRange = 1.4f;
        [Tooltip("Running inside this radius is heard.")]
        [SerializeField, Min(0f)] private float hearingRadius = 4f;
        [SerializeField, Min(0.05f)] private float suspicionSeconds = 1.2f;
        [SerializeField, Min(0.05f)] private float calmDownSeconds = 3f;
        [SerializeField, Min(0f)] private float reactionSeconds = 0.5f;
        [SerializeField, Min(0f)] private float loseSightSeconds = 4f;
        [SerializeField, Min(0f)] private float alertShareRadius = 7f;

        [Header("Attack")]
        [SerializeField, Min(0f)] private float attackRange = 1.5f;
        [SerializeField, Min(0f)] private float attackDepth = 0.9f;
        [Tooltip("Telegraph: time between the warning and the hit.")]
        [SerializeField, Min(0f)] private float attackWindup = 0.55f;
        [SerializeField, Min(0f)] private float attackRecovery = 0.55f;
        [SerializeField, Min(0f)] private float attackCooldown = 0.9f;
        [SerializeField] private Vector3 attackBox = new Vector3(1.7f, 1.5f, 1.6f);

        [Header("Reactions")]
        [SerializeField, Min(0f)] private float staggerSeconds = 0.28f;
        [Tooltip("After flinching, hits cannot interrupt the guard again for this long (a sweep still knocks him down).")]
        [SerializeField, Min(0f)] private float steadySeconds = 1.2f;
        [SerializeField, Min(0f)] private float stunSeconds = 1.8f;
        [Tooltip("Chance to parry a frontal hit and answer with a faster attack (the warden's 'defense and response').")]
        [SerializeField, Range(0f, 1f)] private float blockChance;
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.7f;
        [SerializeField, Range(0.1f, 1f)] private float counterWindupScale = 0.6f;

        public LocalizedText DisplayName => displayName;
        public float MaxHealth => maxHealth;
        public float Damage => damage;
        public float Armor => armor;
        public SweepResistance SweepResistance => sweepResistance;
        public float PatrolSpeed => patrolSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float PatrolWait => patrolWait;
        public float VisionRange => visionRange;
        public float VisionHalfAngle => visionHalfAngle;
        public float CloseDetectRange => closeDetectRange;
        public float HearingRadius => hearingRadius;
        public float SuspicionSeconds => suspicionSeconds;
        public float CalmDownSeconds => calmDownSeconds;
        public float ReactionSeconds => reactionSeconds;
        public float LoseSightSeconds => loseSightSeconds;
        public float AlertShareRadius => alertShareRadius;
        public float AttackRange => attackRange;
        public float AttackDepth => attackDepth;
        public float AttackWindup => attackWindup;
        public float AttackRecovery => attackRecovery;
        public float AttackCooldown => attackCooldown;
        public Vector3 AttackBox => attackBox;
        public float StaggerSeconds => staggerSeconds;
        public float SteadySeconds => steadySeconds;
        public float StunSeconds => stunSeconds;
        public float BlockChance => blockChance;
        public float BlockReduction => blockReduction;
        public float CounterWindupScale => counterWindupScale;
    }
}
