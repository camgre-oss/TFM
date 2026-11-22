using OurLiberty.Player;
using UnityEngine;

namespace OurLiberty.Interaction
{
    // Shared contract for doors, keys, the metal fragment, documents, levers and NPCs.
    public interface IInteractable
    {
        Transform PromptAnchor { get; }
        // Already localized, e.g. "Pick up: Block keys".
        string PromptText { get; }
        bool CanInteract { get; }
        void SetFocused(bool isFocused);
        // Glow for a few seconds (scan pulse).
        void Reveal(float seconds);
        void Interact(PlayerCharacter player);
    }
}
