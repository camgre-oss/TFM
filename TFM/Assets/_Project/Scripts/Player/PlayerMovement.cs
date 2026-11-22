using UnityEngine;

namespace OurLiberty.Player
{
    // 2.5D movement on the floor plane: A/D along X (lateral), W/S along Z (depth), Shift to run.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const float Gravity = -20f;

        [SerializeField] private PlayerCharacter player;

        private CharacterController controller;
        private Vector3 velocity;
        private Vector3 pushVelocity;
        private float pushEnd;
        private float fallSpeed;

        public bool IsSprinting { get; private set; }
        // Set by combat actions that root Sombra in place (attack, sweep, defeat).
        public bool IsLocked { get; set; }
        public float SpeedFactor { get; set; } = 1f;

        private void Awake() => controller = GetComponent<CharacterController>();

        // Dodge, attack lunge and knockback: moves at a fixed velocity for a moment, ignoring input.
        public void Push(Vector3 planarVelocity, float seconds)
        {
            pushVelocity = planarVelocity;
            pushEnd = Time.time + seconds;
        }

        public void Teleport(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            velocity = Vector3.zero;
        }

        private void Update()
        {
            IsSprinting = false;
            if (Time.time < pushEnd)
            {
                velocity = pushVelocity;
            }
            else
            {
                Vector3 target = Vector3.zero;
                if (player.States.IsFree && !IsLocked)
                {
                    Vector2 move = player.Input.Move;
                    if (player.States.Current == PlayerState.Combat)
                    {
                        move.y *= player.Stats.CombatDepthFactor;
                    }
                    IsSprinting = player.Input.IsSprintHeld && move.sqrMagnitude > 0.01f && SpeedFactor >= 1f;
                    float speed = (IsSprinting ? player.Stats.SprintSpeed : player.Stats.WalkSpeed) * SpeedFactor;
                    target = Vector3.ClampMagnitude(new Vector3(move.x, 0f, move.y), 1f) * speed;
                }
                velocity = Vector3.MoveTowards(velocity, target, player.Stats.Acceleration * Time.deltaTime);
            }

            fallSpeed = controller.isGrounded ? -2f : fallSpeed + Gravity * Time.deltaTime;
            controller.Move((velocity + Vector3.up * fallSpeed) * Time.deltaTime);
            player.Sprite.SetVelocity(velocity, IsSprinting);
        }
    }
}
