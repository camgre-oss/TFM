using OurLiberty.Interaction;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Player
{
    // Finds the closest interactable in reach, highlights it, shows the floating prompt and triggers it with E.
    public class PlayerInteractor : MonoBehaviour
    {
        private const float ScanInterval = 0.1f;

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private LayerMask interactableLayers;
        [SerializeField, Min(0.1f)] private float reach = 1.8f;
        [SerializeField, Min(0f)] private float lockSeconds = 0.3f;

        private readonly Collider[] nearby = new Collider[16];
        private IInteractable focused;
        private float nextScan;

        private void OnEnable() => player.Input.OnInteract += Interact;

        private void OnDisable()
        {
            player.Input.OnInteract -= Interact;
            Focus(null);
        }

        private void Update()
        {
            // No prompt behind the pause menu, the map or the end screen.
            if (!player.States.CanInteract || Modal.IsOpen)
            {
                Focus(null);
                return;
            }
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + ScanInterval;
                Focus(FindClosest());
            }
        }

        private IInteractable FindClosest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, reach, nearby, interactableLayers, QueryTriggerInteraction.Collide);
            IInteractable closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                IInteractable candidate = nearby[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract)
                {
                    continue;
                }
                float distance = (nearby[i].ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = candidate;
                }
            }
            return closest;
        }

        private void Focus(IInteractable next)
        {
            if (!ReferenceEquals(next, focused))
            {
                focused?.SetFocused(false);
                focused = next;
                focused?.SetFocused(true);
            }
            // Refreshed every scan: the text changes when the player gets the key a door asks for.
            InteractionPrompt.Instance?.Show(focused);
        }

        private void Interact()
        {
            if (focused == null || !player.States.CanInteract || !focused.CanInteract)
            {
                return;
            }
            IInteractable target = focused;
            player.States.Enter(PlayerState.Interaction, lockSeconds);
            Focus(null);
            target.Interact(player);
        }
    }
}
