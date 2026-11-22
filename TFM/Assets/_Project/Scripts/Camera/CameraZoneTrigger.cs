using System.Collections;
using OurLiberty.Core;
using OurLiberty.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace OurLiberty.Cameras
{
    // Framing volume. By default its camera is live while Sombra is inside (close cell shot, depth corridor,
    // wide courtyard). With holdSeconds > 0 it is a one-shot establishing shot instead: it plays once,
    // freezes Sombra while it holds, and never plays again (prisoner block, courtyard, way out to Quito).
    [RequireComponent(typeof(Collider))]
    public class CameraZoneTrigger : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera zoneCamera;
        [Tooltip("0 = live while inside. Above 0 = one-shot reveal held this long.")]
        [SerializeField, Min(0f)] private float holdSeconds;
        [Tooltip("One-shot only: unique id so the reveal is not replayed after a checkpoint.")]
        [SerializeField] private string revealId;
        [Tooltip("One-shot only, optional: waits for this flag.")]
        [SerializeField] private string requiredFlag;

        private void Awake() => zoneCamera.Priority = 0;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }
            if (holdSeconds <= 0f)
            {
                zoneCamera.Follow = other.transform;
                zoneCamera.Priority = CameraRig.ZonePriority;
                return;
            }
            GameSession session = GameSession.Instance;
            bool isReady = string.IsNullOrEmpty(requiredFlag) || session.HasFlag(requiredFlag);
            if (isReady && !session.HasFlag(revealId))
            {
                session.RaiseFlag(revealId);
                StartCoroutine(PlayReveal());
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (holdSeconds <= 0f && other.CompareTag("Player"))
            {
                zoneCamera.Priority = 0;
            }
        }

        private IEnumerator PlayReveal()
        {
            PlayerCharacter.Current.States.Enter(PlayerState.Cutscene, holdSeconds);
            zoneCamera.Priority = CameraRig.RevealPriority;
            yield return new WaitForSeconds(holdSeconds);
            zoneCamera.Priority = 0;
        }
    }
}
