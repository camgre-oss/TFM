using UnityEngine;

namespace OurLiberty.Core
{
    // Walking through loads the next scene (outer gate to Quito). Inert until the required flag is raised.
    public class SceneExit : MonoBehaviour
    {
        [SerializeField] private string targetScene = GameSession.QuitoScene;
        [SerializeField] private string requiredFlag = Flags.ExitOpened;
        [Tooltip("Optional: raised when the player crosses, before the scene changes.")]
        [SerializeField] private string flagOnExit = Flags.ReachedQuito;

        private void OnTriggerEnter(Collider other)
        {
            GameSession session = GameSession.Instance;
            bool isUnlocked = string.IsNullOrEmpty(requiredFlag) || session.HasFlag(requiredFlag);
            if (!other.CompareTag("Player") || !isUnlocked || session.IsBusy)
            {
                return;
            }
            session.RaiseFlag(flagOnExit);
            session.LoadScene(targetScene);
        }
    }
}
