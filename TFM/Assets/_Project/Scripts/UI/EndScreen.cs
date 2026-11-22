using System.Collections;
using OurLiberty.Core;
using OurLiberty.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    // Closes the demo once the patriot contact is reached, recalling the prisoner decision.
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI summaryLabel;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private LocalizedText freedSummary;
        [SerializeField] private LocalizedText abandonedSummary;

        private void Awake()
        {
            mainMenuButton.onClick.AddListener(() =>
            {
                Modal.Reset();
                GameSession.Instance.ReturnToMenu();
            });
            UiSounds.Attach(this);
            root.SetActive(false);
        }

        private void Start() => GameSession.Instance.OnFlagRaised += HandleFlagRaised;

        private void OnDestroy()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnFlagRaised -= HandleFlagRaised;
            }
        }

        private void HandleFlagRaised(string flag)
        {
            if (flag == Flags.DemoComplete)
            {
                StartCoroutine(ShowAfterDialogue());
            }
        }

        private IEnumerator ShowAfterDialogue()
        {
            while (DialogueRunner.Instance != null && DialogueRunner.Instance.IsRunning)
            {
                yield return null;
            }
            if (Modal.TryOpen(input))
            {
                bool isFreed = DecisionManager.Current == PrisonerDecision.Freed;
                summaryLabel.text = (isFreed ? freedSummary : abandonedSummary).Value;
                root.SetActive(true);
                mainMenuButton.Select();
            }
        }
    }
}
