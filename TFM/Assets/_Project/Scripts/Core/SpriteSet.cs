using System;
using UnityEngine;

namespace OurLiberty.Core
{
    public enum Facing
    {
        Right,
        Left,
        Back,
        Front
    }

    [Serializable]
    public class DirectionalFrames
    {
        [Tooltip("Drawn facing right; facing left mirrors it.")]
        public Sprite[] side;
        public Sprite[] back;
        public Sprite[] front;

        public Sprite[] For(Facing facing)
        {
            if (facing == Facing.Back && back.Length > 0)
            {
                return back;
            }
            if (facing == Facing.Front && front.Length > 0)
            {
                return front;
            }
            return side;
        }
    }

    // All frames of one character. Artists replace the placeholder sprites here; no code changes needed.
    [CreateAssetMenu(fileName = "Sprites_", menuName = "Our Liberty/Sprite Set")]
    public class SpriteSet : ScriptableObject
    {
        [SerializeField] private DirectionalFrames idle = new DirectionalFrames();
        [SerializeField] private DirectionalFrames walk = new DirectionalFrames();
        [Header("Combat poses (side view)")]
        [SerializeField] private Sprite[] attack;
        [SerializeField] private Sprite block;
        [SerializeField] private Sprite hurt;
        [SerializeField] private Sprite defeated;
        [SerializeField, Min(0.5f)] private float idleFramesPerSecond = 2f;
        [SerializeField, Min(0.5f)] private float walkFramesPerSecond = 8f;

        public DirectionalFrames Idle => idle;
        public DirectionalFrames Walk => walk;
        public Sprite[] Attack => attack;
        public Sprite Block => block;
        public Sprite Hurt => hurt;
        public Sprite Defeated => defeated;
        public float IdleFramesPerSecond => idleFramesPerSecond;
        public float WalkFramesPerSecond => walkFramesPerSecond;
    }
}
