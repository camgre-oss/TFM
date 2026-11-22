using System.Collections;
using OurLiberty.AI;
using OurLiberty.Cameras;
using OurLiberty.Combat;
using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Player
{
    // Sombra's fighting moves, unlocked when the weapon is recovered: left click combo, right click block,
    // Q sweep, Alt dodge. R (or quick slot 1) uses a bandage at any time.
    public class PlayerCombat : MonoBehaviour
    {
        private const float AutoFaceRange = 3.5f;

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private LayerMask enemyLayers;

        private readonly Collider[] hits = new Collider[12];
        private Coroutine action;
        private int comboStep;
        private float comboExpires;
        private bool isAttackQueued;
        private float sweepReadyTime;
        private float dodgeReadyTime;
        private float invulnerableUntil;

        public bool IsBlocking { get; private set; }

        // 0..1 for the HUD cooldown dial.
        public float SweepReadiness
        {
            get
            {
                float cooldown = player.Stats.SweepCooldown;
                return cooldown <= 0f ? 1f : 1f - Mathf.Clamp01((sweepReadyTime - Time.time) / cooldown);
            }
        }

        private void OnEnable()
        {
            InputReader input = player.Input;
            input.OnAttack += HandleAttack;
            input.OnSweep += HandleSweep;
            input.OnDodge += HandleDodge;
            input.OnUseBandage += UseBandage;
            input.OnQuickSlot += HandleQuickSlot;
            player.Health.DamageFilter = FilterDamage;
            player.Health.OnDamaged += HandleDamaged;
            player.Health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            InputReader input = player.Input;
            input.OnAttack -= HandleAttack;
            input.OnSweep -= HandleSweep;
            input.OnDodge -= HandleDodge;
            input.OnUseBandage -= UseBandage;
            input.OnQuickSlot -= HandleQuickSlot;
            player.Health.OnDamaged -= HandleDamaged;
            player.Health.OnDied -= HandleDied;
        }

        private void Update()
        {
            bool wantsBlock = player.States.CanFight && action == null && player.Input.IsBlockHeld;
            if (wantsBlock == IsBlocking)
            {
                return;
            }
            IsBlocking = wantsBlock;
            player.Movement.SpeedFactor = IsBlocking ? player.Stats.BlockMoveFactor : 1f;
            if (IsBlocking)
            {
                FaceThreat();
                player.Sprite.Play(SpritePose.Block);
            }
            else if (action == null)
            {
                // An attack started from a block already replaced the pose; do not clear it.
                player.Sprite.ClearPose();
            }
        }

        private void HandleAttack()
        {
            if (!player.States.CanFight)
            {
                return;
            }
            if (action != null)
            {
                isAttackQueued = true;
                return;
            }
            action = StartCoroutine(AttackRoutine());
        }

        private IEnumerator AttackRoutine()
        {
            PlayerStats stats = player.Stats;
            if (Time.time > comboExpires)
            {
                comboStep = 0;
            }
            do
            {
                isAttackQueued = false;
                FaceThreat();
                float direction = player.Sprite.FacingSign;
                player.Sprite.Play(SpritePose.Attack, stats.AttackWindup + stats.AttackRecovery);
                player.Movement.IsLocked = true;
                player.Movement.Push(new Vector3(direction * stats.AttackStepSpeed, 0f, 0f), stats.AttackWindup);
                AudioManager.Play(Sfx.Slash);
                yield return new WaitForSeconds(stats.AttackWindup);

                bool isFinisher = comboStep == stats.ComboDamage.Length - 1;
                Vector3 center = transform.position + new Vector3(direction * stats.AttackReach, stats.AttackBox.y * 0.5f, 0f);
                CombatFx.Instance?.Slash(center, direction, isFinisher ? 2.1f : 1.7f);
                if (Strike(center, stats.AttackBox, stats.ComboDamage[comboStep], false))
                {
                    HitstopManager.Freeze(stats.Hitstop * (isFinisher ? 2f : 1f));
                    CameraRig.Shake(isFinisher ? 0.45f : 0.25f);
                }
                yield return new WaitForSeconds(stats.AttackRecovery);

                comboStep = (comboStep + 1) % stats.ComboDamage.Length;
                comboExpires = Time.time + stats.ComboWindow;
            }
            while (isAttackQueued && comboStep != 0 && player.States.CanFight);

            player.Movement.IsLocked = false;
            action = null;
        }

        private void HandleSweep()
        {
            if (player.States.CanFight && action == null && Time.time >= sweepReadyTime)
            {
                sweepReadyTime = Time.time + player.Stats.SweepCooldown;
                action = StartCoroutine(SweepRoutine());
            }
        }

        // Low circular kick around Sombra: little damage, but knocks down guards with low sweep resistance.
        private IEnumerator SweepRoutine()
        {
            PlayerStats stats = player.Stats;
            player.Movement.IsLocked = true;
            player.Sprite.Play(SpritePose.Attack, stats.SweepSeconds);
            AudioManager.Play(Sfx.Sweep);
            yield return new WaitForSeconds(stats.SweepSeconds * 0.4f);

            Vector3 center = transform.position + Vector3.up * (stats.SweepBox.y * 0.5f);
            CombatFx.Instance?.Slash(center + Vector3.right * 0.7f, 1f, 2.2f);
            CombatFx.Instance?.Slash(center + Vector3.left * 0.7f, -1f, 2.2f);
            if (Strike(center, stats.SweepBox, stats.SweepDamage, true))
            {
                HitstopManager.Freeze(stats.Hitstop);
                CameraRig.Shake(0.35f);
            }
            yield return new WaitForSeconds(stats.SweepSeconds * 0.6f);

            player.Movement.IsLocked = false;
            action = null;
        }

        private bool Strike(Vector3 center, Vector3 size, float damage, bool isSweep)
        {
            int count = Physics.OverlapBoxNonAlloc(center, size * 0.5f, hits, Quaternion.identity, enemyLayers, QueryTriggerInteraction.Ignore);
            bool hasLanded = false;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].TryGetComponent(out IDamageable target) && target.IsAlive)
                {
                    target.TakeDamage(new DamageInfo(damage, transform.position, isSweep));
                    CombatFx.Instance?.Spark(hits[i].bounds.center, new Color(1f, 0.85f, 0.55f));
                    hasLanded = true;
                }
            }
            if (hasLanded)
            {
                AudioManager.Play(Sfx.Hit);
            }
            return hasLanded;
        }

        private void HandleDodge()
        {
            if (!player.States.CanFight || Time.time < dodgeReadyTime)
            {
                return;
            }
            CancelAction();
            PlayerStats stats = player.Stats;
            Vector2 move = player.Input.Move;
            Vector3 direction = move.sqrMagnitude > 0.01f
                ? new Vector3(move.x, 0f, move.y).normalized
                : new Vector3(-player.Sprite.FacingSign, 0f, 0f);
            dodgeReadyTime = Time.time + stats.DodgeSeconds + stats.DodgeCooldown;
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + stats.DodgeInvulnerability);
            player.Movement.Push(direction * (stats.DodgeDistance / stats.DodgeSeconds), stats.DodgeSeconds);
            AudioManager.Play(Sfx.Dodge);
        }

        private void HandleQuickSlot(int slot)
        {
            // Quick bar: slot 1 holds the bandages, the only consumable of the demo.
            if (slot == 0)
            {
                UseBandage();
            }
        }

        private void UseBandage()
        {
            GameSession session = GameSession.Instance;
            Health health = player.Health;
            if (!player.States.IsFree || action != null || session.State.bandages <= 0 || health.Current >= health.Max)
            {
                return;
            }
            session.AddBandages(-1);
            health.Heal(player.Stats.BandageHeal);
            player.States.Enter(PlayerState.Interaction, player.Stats.BandageSeconds);
            AudioManager.Play(Sfx.Heal);
        }

        private float FilterDamage(DamageInfo info)
        {
            if (Time.time < invulnerableUntil || !player.States.IsTargetable)
            {
                return 0f;
            }
            float attackerSide = info.origin.x >= transform.position.x ? 1f : -1f;
            if (IsBlocking && attackerSide == player.Sprite.FacingSign)
            {
                CombatFx.Instance?.Spark(transform.position + new Vector3(attackerSide * 0.5f, 1f, 0f), new Color(0.7f, 0.82f, 1f));
                AudioManager.Play(Sfx.Block);
                return info.amount * (1f - player.Stats.BlockReduction);
            }
            return info.amount;
        }

        private void HandleDamaged(DamageInfo info, float applied)
        {
            PlayerStats stats = player.Stats;
            invulnerableUntil = Time.time + stats.PostHitInvulnerability;
            CameraRig.Shake(IsBlocking ? 0.2f : 0.6f);
            if (IsBlocking || !player.Health.IsAlive)
            {
                return;
            }
            AudioManager.Play(Sfx.Hurt);
            CancelAction();
            float away = transform.position.x >= info.origin.x ? 1f : -1f;
            player.Movement.Push(new Vector3(away * stats.KnockbackSpeed, 0f, 0f), stats.StaggerSeconds * 0.5f);
            player.Sprite.FaceX(-away);
            player.Sprite.Play(SpritePose.Hurt, stats.StaggerSeconds);
            player.States.Enter(PlayerState.Damaged, stats.StaggerSeconds);
        }

        private void HandleDied()
        {
            CancelAction();
            player.Movement.IsLocked = true;
            player.States.Enter(PlayerState.Defeated);
            player.Sprite.Play(SpritePose.Defeated);
            AudioManager.Play(Sfx.Defeat);
            GameSession.Instance.PlayerDefeated();
        }

        private void CancelAction()
        {
            if (action != null)
            {
                StopCoroutine(action);
                action = null;
                player.Movement.IsLocked = false;
            }
        }

        // Turns toward the held direction, or else toward the closest guard in the fight, so a click never
        // swings at empty air with an enemy right behind.
        private void FaceThreat()
        {
            float moveX = player.Input.Move.x;
            if (Mathf.Abs(moveX) > 0.3f)
            {
                player.Sprite.FaceX(moveX);
                return;
            }
            float closest = AutoFaceRange * AutoFaceRange;
            foreach (EnemyStateMachine enemy in CombatTracker.EngagedEnemies)
            {
                Vector3 offset = enemy.transform.position - transform.position;
                if (offset.sqrMagnitude < closest)
                {
                    closest = offset.sqrMagnitude;
                    player.Sprite.FaceX(offset.x);
                }
            }
        }
    }
}
