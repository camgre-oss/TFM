using System.Collections;
using System.Collections.Generic;
using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Player;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace OurLiberty.AI
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Suspicious,
        Alert,
        Chase,
        Attack,
        Stunned,
        Defeated
    }

    // Guard brain with the eight GDD states (Inactivo, Patrulla, Sospecha, Alerta, Persecución, Ataque,
    // Aturdimiento, Derrota). Sight is a cone blocked by walls; running is heard. Every attack is announced
    // by a pose, a pulsing tint, a "!" and a sound before its hitbox opens.
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyStateMachine : MonoBehaviour
    {
        private const float PerceptionInterval = 0.15f;
        private const float EyeHeight = 1.4f;
        private const float ArriveDistance = 0.3f;

        private static readonly List<EnemyStateMachine> All = new List<EnemyStateMachine>();

        [Header("Setup")]
        [SerializeField] private EnemyProfile profile;
        [SerializeField] private Health health;
        [SerializeField] private CharacterSprite sprite;
        [SerializeField] private DamageFlash flash;
        [SerializeField] private TextMeshPro alertLabel;
        [SerializeField] private LayerMask sightBlockers;
        [SerializeField] private LayerMask playerLayers;

        [Header("Level")]
        [Tooltip("Unique per scene, so a defeated guard stays down after a checkpoint restart.")]
        [SerializeField] private string persistentId;
        [Tooltip("Optional: raised on defeat (boss).")]
        [SerializeField] private string flagOnDefeated;
        [Tooltip("Optional: the guard goes straight for Sombra when this flag is raised.")]
        [SerializeField] private string alertOnFlag;
        [Tooltip("Two or more points make the guard patrol; otherwise he keeps his post.")]
        [SerializeField] private Transform[] patrolPoints;
        [Tooltip("Direction a guard at his post looks: -1 left, 1 right.")]
        [SerializeField] private float postFacingX = 1f;

        private readonly Collider[] hits = new Collider[4];
        private NavMeshAgent agent;
        private Transform labelCamera;
        private Coroutine attack;
        private EnemyState restingState;
        private Vector3 post;
        private Vector3 lookDirection;
        private Vector3 lastKnownPosition;
        private Vector3 knockback;
        private float awareness;
        private float lastSeenTime;
        private float nextPerceptionTime;
        private float nextAttackTime;
        private float stateTime;
        private float staggerEnd;
        private float steadyUntil;
        private float patrolWaitEnd;
        private int patrolIndex;
        private bool canSee;
        private bool canHear;
        private bool isCounterQueued;

        public EnemyState State { get; private set; } = EnemyState.Idle;
        public EnemyProfile Profile => profile;
        public bool IsEngaged => State == EnemyState.Alert || State == EnemyState.Chase || State == EnemyState.Attack || State == EnemyState.Stunned;

        private bool IsHeavy => profile.SweepResistance == SweepResistance.High;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;
            health.SetMax(profile.MaxHealth);
            restingState = patrolPoints.Length > 1 ? EnemyState.Patrol : EnemyState.Idle;
            post = transform.position;
            lookDirection = new Vector3(postFacingX, 0f, 0f);
            sprite.FaceX(postFacingX);
            alertLabel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            All.Add(this);
            health.DamageFilter = FilterDamage;
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            All.Remove(this);
            CombatTracker.Forget(this);
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }

        private void Start()
        {
            if (GameSession.Instance.HasFlag(persistentId))
            {
                gameObject.SetActive(false);
                return;
            }
            GameSession.Instance.OnFlagRaised += HandleFlagRaised;
            Enter(restingState);
        }

        private void OnDestroy()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnFlagRaised -= HandleFlagRaised;
            }
        }

        // Called by other guards, by the level (alertOnFlag) and by noise sources.
        public void Alert(Vector3 knownPosition)
        {
            if (State != EnemyState.Defeated && !IsEngaged)
            {
                lastKnownPosition = knownPosition;
                Enter(EnemyState.Alert);
            }
        }

        private void HandleFlagRaised(string flag)
        {
            if (flag == alertOnFlag && PlayerCharacter.Current != null && isActiveAndEnabled)
            {
                Alert(PlayerCharacter.Current.transform.position);
            }
        }

        private void Update()
        {
            if (State == EnemyState.Defeated)
            {
                return;
            }
            PlayerCharacter player = PlayerCharacter.Current;
            bool isTargetable = player != null && player.States.IsTargetable;
            if (Time.time >= nextPerceptionTime)
            {
                nextPerceptionTime = Time.time + PerceptionInterval;
                Perceive(player, isTargetable);
            }

            stateTime += Time.deltaTime;
            if (Time.time < staggerEnd)
            {
                // Hit reaction: stop and slide back; the state resumes when it ends.
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                agent.Move(knockback * Time.deltaTime);
                knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * Time.deltaTime);
            }
            else
            {
                switch (State)
                {
                    case EnemyState.Idle:
                    case EnemyState.Patrol:
                        TickCalm();
                        break;
                    case EnemyState.Suspicious:
                        TickSuspicious();
                        break;
                    case EnemyState.Alert:
                        LookAt(lastKnownPosition);
                        if (stateTime >= profile.ReactionSeconds)
                        {
                            Enter(EnemyState.Chase);
                        }
                        break;
                    case EnemyState.Chase:
                        TickChase(player, isTargetable);
                        break;
                    case EnemyState.Stunned:
                        if (stateTime >= profile.StunSeconds)
                        {
                            sprite.ClearPose();
                            Enter(EnemyState.Chase);
                        }
                        break;
                }
            }

            Vector3 velocity = agent.velocity;
            velocity.y = 0f;
            sprite.SetVelocity(velocity, State == EnemyState.Chase);
            if (velocity.sqrMagnitude > 0.05f)
            {
                lookDirection = velocity.normalized;
            }
        }

        private void LateUpdate()
        {
            if (!alertLabel.gameObject.activeSelf)
            {
                return;
            }
            if (labelCamera == null && Camera.main != null)
            {
                labelCamera = Camera.main.transform;
            }
            if (labelCamera != null)
            {
                alertLabel.transform.rotation = labelCamera.rotation;
            }
        }

        private void Perceive(PlayerCharacter player, bool isTargetable)
        {
            canSee = false;
            canHear = false;
            if (!isTargetable)
            {
                return;
            }
            Vector3 eye = transform.position + Vector3.up * EyeHeight;
            Vector3 target = player.transform.position + Vector3.up * 1.1f;
            Vector3 toTarget = target - eye;
            float distance = toTarget.magnitude;
            toTarget.y = 0f;

            // A guard already in the fight keeps track all around him; a calm one only sees inside his cone.
            bool isInView = distance <= profile.VisionRange && (IsEngaged || Vector3.Angle(lookDirection, toTarget) <= profile.VisionHalfAngle);
            canSee = (isInView || distance <= profile.CloseDetectRange)
                && !Physics.Linecast(eye, target, sightBlockers, QueryTriggerInteraction.Ignore);
            canHear = distance <= profile.HearingRadius && player.Movement.IsSprinting;
            if (canSee || canHear)
            {
                lastKnownPosition = player.transform.position;
            }
            if (canSee)
            {
                lastSeenTime = Time.time;
            }
        }

        private void TickCalm()
        {
            if (canSee || canHear)
            {
                awareness = Mathf.Max(awareness, canSee ? 0.1f : 0.4f);
                Enter(EnemyState.Suspicious);
                return;
            }
            if (agent.pathPending || agent.remainingDistance > ArriveDistance)
            {
                return;
            }
            if (State == EnemyState.Idle)
            {
                // Back at his post: look the way he was placed to look.
                lookDirection = new Vector3(postFacingX, 0f, 0f);
                sprite.FaceX(postFacingX);
            }
            else if (patrolWaitEnd <= 0f)
            {
                patrolWaitEnd = Time.time + profile.PatrolWait;
            }
            else if (Time.time >= patrolWaitEnd)
            {
                patrolWaitEnd = 0f;
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                agent.SetDestination(patrolPoints[patrolIndex].position);
            }
        }

        // Stares while he can see Sombra (awareness fills, faster up close); otherwise walks over to check
        // the last place he saw or heard something while awareness drains.
        private void TickSuspicious()
        {
            if (canSee)
            {
                agent.isStopped = true;
                LookAt(lastKnownPosition);
                float distance = Vector3.Distance(transform.position, lastKnownPosition);
                float closeness = distance < profile.VisionRange * 0.4f ? 3f : 1f;
                awareness += Time.deltaTime / profile.SuspicionSeconds * closeness;
            }
            else
            {
                awareness = canHear ? Mathf.Max(awareness, 0.4f) : awareness - Time.deltaTime / profile.CalmDownSeconds;
                MoveTo(lastKnownPosition, profile.PatrolSpeed);
            }

            if (awareness >= 1f)
            {
                Enter(EnemyState.Alert);
            }
            else if (awareness <= 0f)
            {
                awareness = 0f;
                Enter(restingState);
            }
        }

        private void TickChase(PlayerCharacter player, bool isTargetable)
        {
            if (!isTargetable)
            {
                awareness = 0f;
                Enter(restingState);
                return;
            }
            if (Time.time - lastSeenTime > profile.LoseSightSeconds)
            {
                awareness = 0.6f;
                Enter(EnemyState.Suspicious);
                return;
            }

            Vector3 targetPosition = canSee ? player.transform.position : lastKnownPosition;
            Vector3 offset = targetPosition - transform.position;
            bool isInRange = canSee && Mathf.Abs(offset.x) <= profile.AttackRange && Mathf.Abs(offset.z) <= profile.AttackDepth;
            if (isInRange)
            {
                LookAt(targetPosition);
                if (Time.time >= nextAttackTime)
                {
                    StartAttack(1f);
                    return;
                }
            }
            // Stand beside Sombra on the side the guard already is, at striking distance and at his depth.
            float side = offset.x >= 0f ? 1f : -1f;
            MoveTo(targetPosition - new Vector3(side * profile.AttackRange * 0.75f, 0f, 0f), profile.ChaseSpeed);
        }

        private void MoveTo(Vector3 destination, float speed)
        {
            agent.isStopped = false;
            agent.speed = speed;
            if ((agent.destination - destination).sqrMagnitude > 0.04f)
            {
                agent.SetDestination(destination);
            }
        }

        private void StartAttack(float windupScale)
        {
            StopAttack();
            Enter(EnemyState.Attack);
            attack = StartCoroutine(AttackRoutine(windupScale));
        }

        private IEnumerator AttackRoutine(float windupScale)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            float windup = profile.AttackWindup * windupScale;

            // Telegraph: wind-up pose held for the whole warning, pulsing tint, "!" and a sound.
            flash.SetTelegraph(true);
            ShowLabel("!");
            sprite.Play(SpritePose.Attack, windup * 3f);
            AudioManager.Play(Sfx.Alert, transform.position, 0.5f);
            yield return new WaitForSeconds(windup);

            flash.SetTelegraph(false);
            HideLabel();
            sprite.Play(SpritePose.Attack, profile.AttackRecovery * 1.5f, 0.34f);
            float direction = sprite.FacingSign;
            Vector3 box = profile.AttackBox;
            Vector3 center = transform.position + new Vector3(direction * box.x * 0.5f, box.y * 0.5f, 0f);
            CombatFx.Instance?.Slash(center, direction, box.x);
            AudioManager.Play(Sfx.Slash, transform.position);
            int count = Physics.OverlapBoxNonAlloc(center, box * 0.5f, hits, Quaternion.identity, playerLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].TryGetComponent(out IDamageable target))
                {
                    target.TakeDamage(new DamageInfo(profile.Damage, transform.position));
                }
            }
            yield return new WaitForSeconds(profile.AttackRecovery);

            nextAttackTime = Time.time + profile.AttackCooldown;
            attack = null;
            Enter(EnemyState.Chase);
        }

        private void StopAttack()
        {
            if (attack != null)
            {
                StopCoroutine(attack);
                attack = null;
            }
            flash.SetTelegraph(false);
            HideLabel();
        }

        private float FilterDamage(DamageInfo info)
        {
            float amount = info.amount * (1f - profile.Armor);
            float attackerSide = info.origin.x >= transform.position.x ? 1f : -1f;
            bool canParry = attackerSide == sprite.FacingSign && !info.isSweep && Time.time >= staggerEnd
                && State != EnemyState.Attack && State != EnemyState.Stunned;
            if (canParry && Random.value < profile.BlockChance)
            {
                isCounterQueued = true;
                sprite.Play(SpritePose.Block, 0.3f);
                CombatFx.Instance?.Spark(transform.position + new Vector3(attackerSide * 0.5f, 1.1f, 0f), new Color(0.7f, 0.82f, 1f));
                AudioManager.Play(Sfx.Block, transform.position);
                return amount * (1f - profile.BlockReduction);
            }
            return amount;
        }

        private void HandleDamaged(DamageInfo info, float applied)
        {
            lastKnownPosition = info.origin;
            lastSeenTime = Time.time;
            if (!health.IsAlive)
            {
                return;
            }
            float away = transform.position.x >= info.origin.x ? 1f : -1f;

            if (info.isSweep && !IsHeavy)
            {
                StopAttack();
                Stagger(away, 0.25f, 5f);
                sprite.Play(SpritePose.Hurt, profile.StunSeconds);
                Enter(EnemyState.Stunned);
                return;
            }
            if (isCounterQueued)
            {
                isCounterQueued = false;
                StartAttack(profile.CounterWindupScale);
                return;
            }
            // The warden barely flinches and finishes his swing; a basic guard is pushed back and interrupted,
            // then keeps his footing for a moment: hits still hurt, but a click chain cannot hold him until he drops.
            bool flinches = IsHeavy || Time.time >= steadyUntil;
            if (flinches)
            {
                Stagger(away, IsHeavy ? 0.08f : profile.StaggerSeconds, IsHeavy ? 1.2f : 4f);
            }
            if (flinches && !IsHeavy && State != EnemyState.Stunned)
            {
                StopAttack();
                sprite.Play(SpritePose.Hurt, profile.StaggerSeconds);
                nextAttackTime = Mathf.Max(nextAttackTime, staggerEnd + 0.3f);
                steadyUntil = staggerEnd + profile.SteadySeconds;
            }
            // Being hit always pulls a guard into the fight, unless he is busy finishing a swing or knocked down.
            bool isMidSwing = State == EnemyState.Attack && attack != null;
            if (!isMidSwing && State != EnemyState.Stunned)
            {
                Enter(EnemyState.Chase);
            }
        }

        private void Stagger(float away, float seconds, float speed)
        {
            staggerEnd = Mathf.Max(staggerEnd, Time.time + seconds);
            knockback = new Vector3(away * speed, 0f, 0f);
        }

        private void HandleDied()
        {
            StopAttack();
            Enter(EnemyState.Defeated);
            agent.enabled = false;
            foreach (Collider body in GetComponentsInChildren<Collider>())
            {
                body.enabled = false;
            }
            sprite.SetVelocity(Vector3.zero, false);
            sprite.Play(SpritePose.Defeated);
            AudioManager.Play(Sfx.Defeat, transform.position);
            GameSession.Instance.RaiseFlag(persistentId);
            GameSession.Instance.RaiseFlag(flagOnDefeated);
        }

        private void Enter(EnemyState next)
        {
            State = next;
            stateTime = 0f;
            CombatTracker.SetEngaged(this, IsEngaged);
            switch (next)
            {
                case EnemyState.Idle:
                    HideLabel();
                    MoveTo(post, profile.PatrolSpeed);
                    break;
                case EnemyState.Patrol:
                    HideLabel();
                    patrolWaitEnd = 0f;
                    MoveTo(patrolPoints[patrolIndex].position, profile.PatrolSpeed);
                    break;
                case EnemyState.Suspicious:
                    ShowLabel("?");
                    break;
                case EnemyState.Alert:
                    ShowLabel("!");
                    agent.isStopped = true;
                    awareness = 1f;
                    lastSeenTime = Time.time;
                    AudioManager.Play(Sfx.Alert, transform.position);
                    // Guards shout for help: nearby calm guards join, which is why groups are dangerous.
                    foreach (EnemyStateMachine other in All)
                    {
                        if (other != this && (other.transform.position - transform.position).sqrMagnitude <= profile.AlertShareRadius * profile.AlertShareRadius)
                        {
                            other.Alert(lastKnownPosition);
                        }
                    }
                    break;
                case EnemyState.Chase:
                    HideLabel();
                    lastSeenTime = Mathf.Max(lastSeenTime, Time.time - profile.LoseSightSeconds * 0.5f);
                    break;
                case EnemyState.Stunned:
                    agent.isStopped = true;
                    ShowLabel("*");
                    break;
                case EnemyState.Defeated:
                    HideLabel();
                    break;
            }
        }

        private void LookAt(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                lookDirection = direction.normalized;
                sprite.FaceX(direction.x);
            }
        }

        private void ShowLabel(string text)
        {
            alertLabel.text = text;
            alertLabel.gameObject.SetActive(true);
        }

        private void HideLabel() => alertLabel.gameObject.SetActive(false);
    }
}
