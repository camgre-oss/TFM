using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OurLiberty.Core
{
    public enum DialogueDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    // Single entry point for player input. The Gameplay, Dialogue and Menu maps are mutually exclusive,
    // so W/A/S/D either move Sombra or pick a dialogue option, never both.
    [CreateAssetMenu(fileName = "InputReader", menuName = "Our Liberty/Input Reader")]
    public class InputReader : ScriptableObject
    {
        [SerializeField] private InputActionAsset actions;

        [NonSerialized] private bool isBound;
        [NonSerialized] private InputActionMap gameplay;
        [NonSerialized] private InputActionMap dialogue;
        [NonSerialized] private InputActionMap menu;
        [NonSerialized] private InputAction move;
        [NonSerialized] private InputAction sprint;
        [NonSerialized] private InputAction block;

        public event Action OnInteract;
        public event Action OnScan;
        public event Action OnAttack;
        public event Action OnSweep;
        public event Action OnDodge;
        public event Action OnUseBandage;
        public event Action<int> OnQuickSlot;
        public event Action OnToggleMap;
        public event Action OnPause;
        public event Action<DialogueDirection> OnDialogueOption;
        public event Action OnDialogueAdvance;
        public event Action OnMenuCancel;
        public event Action OnMenuSubmit;

        public InputActionAsset Actions => actions;
        public bool IsGameplayEnabled => isBound && gameplay.enabled;

        public Vector2 Move => Bound().move.enabled ? move.ReadValue<Vector2>() : Vector2.zero;
        public bool IsSprintHeld => Bound().sprint.enabled && sprint.IsPressed();
        public bool IsBlockHeld => Bound().block.enabled && block.IsPressed();

        public void EnableGameplay() => Switch(Bound().gameplay);
        public void EnableDialogue() => Switch(Bound().dialogue);
        public void EnableMenu() => Switch(Bound().menu);

        private void Switch(InputActionMap active)
        {
            gameplay.Disable();
            dialogue.Disable();
            menu.Disable();
            active.Enable();
        }

        private InputReader Bound()
        {
            if (isBound)
            {
                return this;
            }
            if (actions == null)
            {
                throw new InvalidOperationException($"{name}: no InputActionAsset assigned.");
            }
            gameplay = actions.FindActionMap("Gameplay", true);
            dialogue = actions.FindActionMap("Dialogue", true);
            menu = actions.FindActionMap("Menu", true);
            move = gameplay.FindAction("Move", true);
            sprint = gameplay.FindAction("Sprint", true);
            block = gameplay.FindAction("Block", true);

            Bind(gameplay, "Interact", () => OnInteract?.Invoke());
            Bind(gameplay, "Scan", () => OnScan?.Invoke());
            Bind(gameplay, "Attack", () => OnAttack?.Invoke());
            Bind(gameplay, "Sweep", () => OnSweep?.Invoke());
            Bind(gameplay, "Dodge", () => OnDodge?.Invoke());
            Bind(gameplay, "UseBandage", () => OnUseBandage?.Invoke());
            Bind(gameplay, "ToggleMap", () => OnToggleMap?.Invoke());
            Bind(gameplay, "Pause", () => OnPause?.Invoke());
            // One action bound to the nine number keys; the key that fired tells the slot.
            gameplay.FindAction("QuickSlot", true).performed += context =>
            {
                if (int.TryParse(context.control.name, out int digit) && digit >= 1 && digit <= 9)
                {
                    OnQuickSlot?.Invoke(digit - 1);
                }
            };

            Bind(dialogue, "OptionUp", () => OnDialogueOption?.Invoke(DialogueDirection.Up));
            Bind(dialogue, "OptionDown", () => OnDialogueOption?.Invoke(DialogueDirection.Down));
            Bind(dialogue, "OptionLeft", () => OnDialogueOption?.Invoke(DialogueDirection.Left));
            Bind(dialogue, "OptionRight", () => OnDialogueOption?.Invoke(DialogueDirection.Right));
            Bind(dialogue, "Advance", () => OnDialogueAdvance?.Invoke());
            Bind(dialogue, "Pause", () => OnPause?.Invoke());

            Bind(menu, "Cancel", () => OnMenuCancel?.Invoke());
            Bind(menu, "Submit", () => OnMenuSubmit?.Invoke());
            Bind(menu, "ToggleMap", () => OnToggleMap?.Invoke());
            isBound = true;
            return this;
        }

        private static void Bind(InputActionMap map, string actionName, Action callback)
        {
            map.FindAction(actionName, true).performed += _ => callback();
        }
    }
}
