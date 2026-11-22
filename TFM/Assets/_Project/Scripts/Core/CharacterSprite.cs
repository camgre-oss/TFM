using UnityEngine;
using UnityEngine.Rendering;

namespace OurLiberty.Core
{
    public enum SpritePose
    {
        None,
        Attack,
        Block,
        Hurt,
        Defeated
    }

    // 2.5D character visual: a flipbook that picks one of four facings from the movement direction,
    // stays upright and yaw-aligned with the camera, and casts a real shadow on the 3D floor.
    public class CharacterSprite : MonoBehaviour
    {
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteSet sprites;
        [SerializeField, Min(0.01f)] private float movingThreshold = 0.2f;
        [SerializeField, Min(1f)] private float runPlaybackMultiplier = 1.5f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 1f;

        private Transform visual;
        private Transform cameraTransform;
        private MaterialPropertyBlock propertyBlock;
        private SpritePose pose;
        private float poseStart;
        private float poseDuration;
        private float walkClock;
        private int lastWalkFrame;
        private bool isMoving;
        private bool isRunning;

        public Facing Facing { get; private set; } = Facing.Right;
        public float FacingSign => Facing == Facing.Left ? -1f : 1f;
        public SpriteRenderer Renderer => spriteRenderer;

        private void Awake()
        {
            visual = spriteRenderer.transform;
            propertyBlock = new MaterialPropertyBlock();
            spriteRenderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            spriteRenderer.receiveShadows = true;
        }

        public void SetVelocity(Vector3 planarVelocity, bool running)
        {
            isMoving = planarVelocity.sqrMagnitude > movingThreshold * movingThreshold;
            isRunning = running;
            if (!isMoving || pose != SpritePose.None)
            {
                return;
            }
            // Depth wins only when clearly dominant, so diagonals keep the more readable side view.
            if (Mathf.Abs(planarVelocity.z) > Mathf.Abs(planarVelocity.x) * 1.5f)
            {
                Facing = planarVelocity.z > 0f ? Facing.Back : Facing.Front;
            }
            else
            {
                Facing = planarVelocity.x >= 0f ? Facing.Right : Facing.Left;
            }
        }

        public void FaceX(float directionX)
        {
            if (Mathf.Abs(directionX) > 0.01f)
            {
                Facing = directionX > 0f ? Facing.Right : Facing.Left;
            }
        }

        // Combat poses only exist in side view, so a pose forces a left/right facing.
        // startProgress skips into the attack frames (0.34 starts on the strike frame of a three-frame attack).
        public void Play(SpritePose newPose, float duration = float.PositiveInfinity, float startProgress = 0f)
        {
            if (pose == SpritePose.Defeated)
            {
                return;
            }
            if (Facing == Facing.Back || Facing == Facing.Front)
            {
                Facing = Facing.Right;
            }
            pose = newPose;
            poseStart = startProgress > 0f ? Time.time - duration * startProgress : Time.time;
            poseDuration = duration;
        }

        public void ClearPose()
        {
            if (pose != SpritePose.Defeated)
            {
                pose = SpritePose.None;
            }
        }

        public void SetFlash(Color color, float amount)
        {
            spriteRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(FlashColorId, color);
            propertyBlock.SetFloat(FlashAmountId, amount);
            spriteRenderer.SetPropertyBlock(propertyBlock);
        }

        private void LateUpdate()
        {
            if (pose != SpritePose.None && pose != SpritePose.Defeated && Time.time >= poseStart + poseDuration)
            {
                pose = SpritePose.None;
            }
            Sprite frame = ResolveFrame();
            if (frame != null)
            {
                spriteRenderer.sprite = frame;
            }

            if (cameraTransform == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return;
                }
                cameraTransform = mainCamera.transform;
            }
            // Yaw-only billboard: the sprite stays vertical so feet and shadow keep touching the floor.
            // Mirroring uses scale, which works with any shader (Cull Off) and also flips the shadow.
            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                visual.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }
            visual.localScale = new Vector3(FacingSign, 1f, 1f);
        }

        private Sprite ResolveFrame()
        {
            switch (pose)
            {
                case SpritePose.Attack:
                    Sprite[] attack = sprites.Attack;
                    if (attack.Length > 0)
                    {
                        float progress = Mathf.Clamp01((Time.time - poseStart) / Mathf.Max(0.01f, poseDuration));
                        return attack[Mathf.Min(attack.Length - 1, (int)(progress * attack.Length))];
                    }
                    break;
                case SpritePose.Block:
                    return sprites.Block != null ? sprites.Block : Loop(sprites.Idle.side, Time.time * sprites.IdleFramesPerSecond);
                case SpritePose.Hurt:
                    return sprites.Hurt != null ? sprites.Hurt : Loop(sprites.Idle.side, Time.time * sprites.IdleFramesPerSecond);
                case SpritePose.Defeated:
                    return sprites.Defeated != null ? sprites.Defeated : Loop(sprites.Idle.side, 0f);
            }

            if (!isMoving)
            {
                return Loop(sprites.Idle.For(Facing), Time.time * sprites.IdleFramesPerSecond);
            }
            walkClock += Time.deltaTime * sprites.WalkFramesPerSecond * (isRunning ? runPlaybackMultiplier : 1f);
            Sprite[] walk = sprites.Walk.For(Facing);
            int frame = walk.Length > 0 ? (int)walkClock % walk.Length : 0;
            // Feet land on the even frames of the four-frame cycle.
            if (frame != lastWalkFrame && frame % 2 == 0 && footstepVolume > 0f)
            {
                AudioManager.Play(Sfx.Footstep, transform.position, footstepVolume * (isRunning ? 1f : 0.6f));
            }
            lastWalkFrame = frame;
            return walk.Length > 0 ? walk[frame] : null;
        }

        private static Sprite Loop(Sprite[] frames, float clock)
        {
            return frames.Length > 0 ? frames[(int)clock % frames.Length] : null;
        }
    }
}
