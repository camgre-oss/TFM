using UnityEngine;

namespace OurLiberty.Core
{
    // Saves when the player walks through its trigger, or as soon as a flag is raised
    // (after the prisoner decision, after the weapon pickup). Respawn happens at this transform.
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "checkpoint.";
        [Tooltip("Optional: save when this flag is raised instead of when the player walks in.")]
        [SerializeField] private string saveOnFlag;

        private void Start()
        {
            if (!string.IsNullOrEmpty(saveOnFlag))
            {
                GameSession.Instance.OnFlagRaised += HandleFlagRaised;
            }
        }

        private void OnDestroy()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnFlagRaised -= HandleFlagRaised;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (string.IsNullOrEmpty(saveOnFlag) && other.CompareTag("Player"))
            {
                GameSession.Instance.SaveCheckpoint(checkpointId, transform.position);
            }
        }

        private void HandleFlagRaised(string flag)
        {
            if (flag == saveOnFlag)
            {
                GameSession.Instance.SaveCheckpoint(checkpointId, transform.position);
            }
        }
    }
}
