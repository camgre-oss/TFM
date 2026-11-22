using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Interaction
{
    // Optional reading. Never blocks progress and can be read again.
    public class LoreDocument : Interactable
    {
        [Header("Document")]
        [SerializeField] private LocalizedText title;
        [SerializeField] private LocalizedText body;

        protected override LocalizedText DisplayName => title;

        public override void Interact(PlayerCharacter player)
        {
            AudioManager.Play(Sfx.Pickup, 0.5f);
            DocumentView.Instance.Show(title, body);
        }
    }
}
