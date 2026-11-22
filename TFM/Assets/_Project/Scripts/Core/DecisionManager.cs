using System.Collections;
using OurLiberty.Cameras;
using OurLiberty.Dialogue;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Core
{
    public enum PrisonerDecision
    {
        Undecided,
        Freed,
        Abandoned
    }

    // Records the prisoner decision the moment a dialogue option raises its flag, and plays its immediate cost:
    // freeing them keeps Sombra in the block for a few seconds. LevelFlowController and the doors react to
    // the same flags, so the consequences (guards, distraction, lateral route) need no extra wiring here.
    public class DecisionManager : MonoBehaviour
    {
        private const string SavedDecisionKey = "save.prisoner_decision";

        [SerializeField, Min(0f)] private float freeingSeconds = 3.5f;
        [SerializeField] private LocalizedText freedMessage;
        [SerializeField] private LocalizedText abandonedMessage;

        private bool isResolving;

        public static PrisonerDecision Current
        {
            get
            {
                GameSession session = GameSession.Instance;
                if (session.HasFlag(Flags.PrisonersFreed))
                {
                    return PrisonerDecision.Freed;
                }
                return session.HasFlag(Flags.PrisonersAbandoned) ? PrisonerDecision.Abandoned : PrisonerDecision.Undecided;
            }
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
            bool isDecision = flag == Flags.PrisonersFreed || flag == Flags.PrisonersAbandoned;
            if (!isDecision || isResolving || GameSession.Instance.HasFlag(Flags.DecisionMade))
            {
                return;
            }
            isResolving = true;
            // Kept outside the checkpoint state so a sequel can read the choice.
            PlayerPrefs.SetInt(SavedDecisionKey, (int)Current);
            StartCoroutine(PlayConsequence(flag == Flags.PrisonersFreed));
        }

        // The conversation finishes first. Freeing then holds Sombra in the block while the cells empty.
        // DecisionMade is raised last: the checkpoint and the gate ahead wait for it.
        private IEnumerator PlayConsequence(bool isFreed)
        {
            while (DialogueRunner.Instance != null && DialogueRunner.Instance.IsRunning)
            {
                yield return null;
            }
            if (isFreed)
            {
                PlayerCharacter.Current.States.Enter(PlayerState.Cutscene, freeingSeconds);
                Hud.Instance?.Notify(freedMessage, freeingSeconds + 1.5f);
                AudioManager.Play(Sfx.Alert);
                CameraRig.Shake(0.5f);
                yield return new WaitForSeconds(freeingSeconds);
                GameSession.Instance.RaiseFlag(Flags.PrisonersGone);
            }
            else
            {
                Hud.Instance?.Notify(abandonedMessage);
            }
            GameSession.Instance.RaiseFlag(Flags.DecisionMade);
        }
    }
}
