using OurLiberty.AI;
using OurLiberty.Core;
using OurLiberty.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

namespace OurLiberty.Cameras
{
    // Owns the shared virtual cameras; the highest priority wins and Cinemachine blends between them.
    // Exploration follows Sombra with a dead zone and look-ahead; zone volumes, combat, one-shot reveals and
    // dialogue override it in that order. The player never rotates the camera, which keeps sprites readable.
    public class CameraRig : MonoBehaviour
    {
        public const int ZonePriority = 20;
        public const int CombatPriority = 30;
        public const int RevealPriority = 40;
        public const int DialoguePriority = 50;

        [SerializeField] private CinemachineCamera explorationCamera;
        [SerializeField] private CinemachineCamera combatCamera;
        [SerializeField] private CinemachineCamera dialogueCamera;
        [SerializeField] private Transform dialogueAnchor;
        [SerializeField] private CinemachineImpulseSource impulse;
        [Tooltip("Depth of field blended in while a conversation is on.")]
        [SerializeField] private Volume dialogueVolume;

        private static CameraRig instance;

        private float dialogueWeight;

        private void Awake()
        {
            instance = this;
            dialogueVolume.weight = 0f;
        }

        private void Start()
        {
            Transform player = PlayerCharacter.Current.transform;
            explorationCamera.Follow = player;
            combatCamera.Follow = player;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // strength 1 = a heavy hit. Scaled by the accessibility setting, 0 turns shake off.
        public static void Shake(float strength)
        {
            float scaled = strength * GameSettings.Get(Setting.CameraShake);
            if (instance != null && scaled > 0.001f)
            {
                instance.impulse.GenerateImpulseWithForce(scaled);
            }
        }

        // Frames Sombra and the speaker together; pass null when the conversation ends.
        public static void SetDialogue(Transform speaker)
        {
            if (instance == null)
            {
                return;
            }
            bool isActive = speaker != null;
            if (isActive)
            {
                instance.dialogueAnchor.position = (PlayerCharacter.Current.transform.position + speaker.position) * 0.5f;
            }
            instance.dialogueCamera.Priority = isActive ? DialoguePriority : 0;
            instance.dialogueWeight = isActive ? 1f : 0f;
        }

        private void Update()
        {
            combatCamera.Priority = CombatTracker.IsActive ? CombatPriority : 0;
            dialogueVolume.weight = Mathf.MoveTowards(dialogueVolume.weight, dialogueWeight, Time.unscaledDeltaTime * 3f);
        }
    }
}
