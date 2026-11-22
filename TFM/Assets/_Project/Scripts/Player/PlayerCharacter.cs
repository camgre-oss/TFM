using OurLiberty.Combat;
using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Player
{
    // Root of the Sombra prefab: the one place other systems reach the player through, without scene wiring.
    [DefaultExecutionOrder(-100)]
    public class PlayerCharacter : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerStats stats;
        [SerializeField] private PlayerStateMachine states;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Health health;
        [SerializeField] private CharacterSprite sprite;

        public static PlayerCharacter Current { get; private set; }

        public InputReader Input => input;
        public PlayerStats Stats => stats;
        public PlayerStateMachine States => states;
        public PlayerMovement Movement => movement;
        public PlayerCombat Combat => combat;
        public Health Health => health;
        public CharacterSprite Sprite => sprite;

        private void Awake()
        {
            Current = this;
            health.SetMax(stats.MaxHealth);
        }

        private void OnEnable() => input.EnableGameplay();

        private void Start()
        {
            if (GameSession.Instance.TryTakePendingSpawn(out Vector3 spawn))
            {
                movement.Teleport(spawn);
            }
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
