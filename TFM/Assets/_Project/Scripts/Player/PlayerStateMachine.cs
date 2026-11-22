using System;
using OurLiberty.AI;
using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Player
{
    public enum PlayerState
    {
        Exploration,
        Interaction,
        Dialogue,
        Combat,
        Damaged,
        Defeated,
        Cutscene
    }

    // Exploration and Combat are the two free states (which one depends on whether any guard is after Sombra).
    // Every other state is entered explicitly, blocks incompatible actions and returns to the free state when
    // it expires or is released. Defeated is final until the checkpoint reloads.
    public class PlayerStateMachine : MonoBehaviour
    {
        private float timedStateEnd = float.PositiveInfinity;

        public PlayerState Current { get; private set; } = PlayerState.Exploration;

        public bool IsFree => Current == PlayerState.Exploration || Current == PlayerState.Combat;
        public bool IsArmed => GameSession.Instance.HasFlag(Flags.WeaponRecovered);
        public bool CanFight => IsFree && IsArmed;
        public bool CanInteract => Current == PlayerState.Exploration;
        public bool IsTargetable => Current != PlayerState.Defeated && Current != PlayerState.Dialogue && Current != PlayerState.Cutscene;

        public event Action<PlayerState> OnChanged;

        public void Enter(PlayerState state, float seconds = float.PositiveInfinity)
        {
            if (Current == PlayerState.Defeated)
            {
                return;
            }
            timedStateEnd = Time.time + seconds;
            Set(state);
        }

        // Ends Dialogue, Cutscene or any timed state early.
        public void Release()
        {
            if (Current != PlayerState.Defeated)
            {
                Set(FreeState());
            }
        }

        private void Update()
        {
            if (Current == PlayerState.Defeated)
            {
                return;
            }
            if (IsFree || Time.time >= timedStateEnd)
            {
                Set(FreeState());
            }
        }

        private static PlayerState FreeState() => CombatTracker.IsActive ? PlayerState.Combat : PlayerState.Exploration;

        private void Set(PlayerState next)
        {
            if (next == Current)
            {
                return;
            }
            if (next == PlayerState.Exploration || next == PlayerState.Combat)
            {
                timedStateEnd = float.PositiveInfinity;
            }
            Current = next;
            OnChanged?.Invoke(next);
        }
    }
}
