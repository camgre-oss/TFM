using OurLiberty.Cameras;
using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Dialogue
{
    // Narrative conversations: Sombra stops, the camera closes in on both speakers, the line types out.
    // Space completes the line or continues; W/A/S/D pick an option from the cross.
    public class DialogueRunner : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private DialogueView view;
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

        private DialogueData dialogue;
        private int lineIndex;
        private float typedCharacters;
        private bool isTyping;

        public static DialogueRunner Instance { get; private set; }

        public bool IsRunning => dialogue != null;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEnable()
        {
            input.OnDialogueAdvance += Advance;
            input.OnDialogueOption += Choose;
        }

        private void OnDisable()
        {
            input.OnDialogueAdvance -= Advance;
            input.OnDialogueOption -= Choose;
        }

        public void Begin(DialogueData conversation, Transform speaker)
        {
            if (IsRunning || conversation.Lines.Count == 0)
            {
                return;
            }
            dialogue = conversation;
            PlayerCharacter player = PlayerCharacter.Current;
            player.Sprite.FaceX(speaker.position.x - player.transform.position.x);
            player.States.Enter(PlayerState.Dialogue);
            input.EnableDialogue();
            CameraRig.SetDialogue(speaker);
            Hud.Instance?.SetVisible(false);
            view.SetVisible(true);
            ShowLine(0);
        }

        private void Update()
        {
            if (!isTyping || HitstopManager.IsPaused)
            {
                return;
            }
            typedCharacters += charactersPerSecond * Time.unscaledDeltaTime;
            if (!view.RevealCharacters((int)typedCharacters))
            {
                FinishTyping();
            }
        }

        private void ShowLine(int index)
        {
            if (index < 0 || index >= dialogue.Lines.Count)
            {
                End();
                return;
            }
            lineIndex = index;
            DialogueLine line = dialogue.Lines[index];
            GameSession.Instance.RaiseFlag(line.raiseFlag);
            view.ShowLine(line);
            typedCharacters = 0f;
            isTyping = true;
        }

        private void FinishTyping()
        {
            isTyping = false;
            view.ShowOptions(dialogue.Lines[lineIndex]);
        }

        private void Advance()
        {
            if (!IsRunning)
            {
                return;
            }
            if (isTyping)
            {
                FinishTyping();
                return;
            }
            DialogueLine line = dialogue.Lines[lineIndex];
            if (line.options.Count > 0)
            {
                return;
            }
            AudioManager.Play(Sfx.UiClick);
            if (line.isLast)
            {
                End();
            }
            else
            {
                ShowLine(line.nextLine >= 0 ? line.nextLine : lineIndex + 1);
            }
        }

        private void Choose(DialogueDirection direction)
        {
            if (!IsRunning || isTyping)
            {
                return;
            }
            foreach (DialogueOption option in dialogue.Lines[lineIndex].options)
            {
                if (option.direction == direction)
                {
                    AudioManager.Play(Sfx.UiClick);
                    GameSession.Instance.RaiseFlag(option.raiseFlag);
                    ShowLine(option.nextLine);
                    return;
                }
            }
        }

        private void End()
        {
            dialogue = null;
            isTyping = false;
            view.SetVisible(false);
            Hud.Instance?.SetVisible(true);
            CameraRig.SetDialogue(null);
            input.EnableGameplay();
            PlayerCharacter.Current.States.Release();
        }
    }
}
