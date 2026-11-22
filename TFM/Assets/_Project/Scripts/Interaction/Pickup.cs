using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Interaction
{
    public class Pickup : Interactable
    {
        [Header("Pickup")]
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;
        [Tooltip("Optional: raised on pickup (keys taken, weapon recovered).")]
        [SerializeField] private string flagOnPickup;

        protected override LocalizedText DisplayName => item.DisplayName;

        public override void Interact(PlayerCharacter player)
        {
            GameSession session = GameSession.Instance;
            // Used-up flag and item first: a checkpoint triggered by flagOnPickup must already include them.
            MarkUsedUp();
            if (item.Kind == ItemKind.Bandage)
            {
                session.AddBandages(amount);
            }
            else
            {
                session.AddItem(item.Id);
            }
            session.RaiseFlag(flagOnPickup);

            Hud.Instance?.Notify(new LocalizedText(
                $"<b>{item.DisplayName.en}</b>\n<size=80%>{item.Description.en}</size>",
                $"<b>{item.DisplayName.es}</b>\n<size=80%>{item.Description.es}</size>"), 4f);
            AudioManager.Play(Sfx.Pickup);
            gameObject.SetActive(false);
        }

        protected override void RestoreUsedUp() => gameObject.SetActive(false);
    }
}
