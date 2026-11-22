using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Dialogue;

namespace OurLiberty.UI
{
    // Pause menu, map, documents and the end screen share one rule: only one at a time, time frozen,
    // input routed to menus; closing hands input back to whatever was running underneath.
    public static class Modal
    {
        public static bool IsOpen { get; private set; }

        public static bool TryOpen(InputReader input)
        {
            if (IsOpen || GameSession.Instance.IsBusy)
            {
                return false;
            }
            IsOpen = true;
            HitstopManager.SetPaused(true);
            input.EnableMenu();
            return true;
        }

        public static void Close(InputReader input)
        {
            if (!IsOpen)
            {
                return;
            }
            Reset();
            if (DialogueRunner.Instance != null && DialogueRunner.Instance.IsRunning)
            {
                input.EnableDialogue();
            }
            else
            {
                input.EnableGameplay();
            }
        }

        // For leaving the scene with a modal open (restart from checkpoint, back to menu).
        public static void Reset()
        {
            IsOpen = false;
            HitstopManager.SetPaused(false);
        }
    }
}
