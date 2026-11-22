using OurLiberty.Core;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Map
{
    // A room or wing of the active map. Its box collider is both the shape drawn on the map and the trigger
    // that lifts the fog of war when Sombra walks in.
    [RequireComponent(typeof(BoxCollider))]
    public class MapZone : MonoBehaviour
    {
        [SerializeField] private string zoneId = "zone.";
        [Tooltip("Empty = no label on the map and no name banner on entry.")]
        [SerializeField] private LocalizedText displayName;
        [Tooltip("Architecture Sombra never enters (other wings, perimeter): always drawn, as a faint silhouette.")]
        [SerializeField] private bool isBackdrop;
        [Tooltip("Optional: the zone only exists on the map once this flag is raised, drawn as a highlighted route.")]
        [SerializeField] private string routeFlag;

        public LocalizedText DisplayName => displayName;
        public bool IsBackdrop => isBackdrop;
        public bool IsRoute => !string.IsNullOrEmpty(routeFlag);

        public bool IsDrawn
        {
            get
            {
                GameSession session = GameSession.Instance;
                if (IsRoute && !session.HasFlag(routeFlag))
                {
                    return false;
                }
                return isBackdrop || IsRoute || session.State.revealedZones.Contains(zoneId);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isBackdrop || !other.CompareTag("Player") || GameSession.Instance.State.revealedZones.Contains(zoneId))
            {
                return;
            }
            GameSession.Instance.State.revealedZones.Add(zoneId);
            if (!displayName.IsEmpty)
            {
                Hud.Instance?.ShowZoneName(displayName);
            }
        }
    }
}
