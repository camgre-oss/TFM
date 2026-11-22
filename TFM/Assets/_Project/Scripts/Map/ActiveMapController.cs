using System.Collections.Generic;
using OurLiberty.Core;
using OurLiberty.Interaction;
using OurLiberty.Player;
using OurLiberty.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.Map
{
    // M opens a plan of the current scene drawn in ink on aged paper. It is generated from the MapZone volumes
    // of whatever scene is loaded, so the prison shows its star plan and Quito shows the quarter with no
    // per-scene code: fog of war per zone, live position, active objective, door states and the side route.
    public class ActiveMapController : MonoBehaviour
    {
        private struct ZoneGraphic
        {
            public MapZone zone;
            public Image fill;
            public TextMeshProUGUI label;
        }

        private struct DoorGraphic
        {
            public Door door;
            public Image icon;
        }

        [SerializeField] private InputReader input;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private RectTransform drawingArea;
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI objectiveLabel;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform objectiveMarker;
        [SerializeField] private Sprite doorSprite;
        [SerializeField] private LocalizedText title;

        [Header("Ink")]
        [SerializeField] private Color backdropColor = new Color(0.23f, 0.16f, 0.12f, 0.2f);
        [SerializeField] private Color zoneColor = new Color(0.23f, 0.16f, 0.12f, 0.6f);
        [SerializeField] private Color routeColor = new Color(0.79f, 0.64f, 0.36f, 0.85f);
        [SerializeField] private Color openDoorColor = new Color(0.33f, 0.5f, 0.3f);
        [SerializeField] private Color lockedDoorColor = new Color(0.56f, 0.23f, 0.2f);
        [SerializeField] private Color mechanismDoorColor = new Color(0.79f, 0.64f, 0.36f);
        [SerializeField, Min(0f)] private float padding = 30f;

        private readonly List<ZoneGraphic> zones = new List<ZoneGraphic>();
        private readonly List<DoorGraphic> doors = new List<DoorGraphic>();
        private Vector2 worldCenter;
        private float scale;
        private bool isBuilt;
        private bool isOpen;

        private void Awake() => SetVisible(false);

        private void OnEnable()
        {
            input.OnToggleMap += Toggle;
            input.OnMenuCancel += Close;
        }

        private void OnDisable()
        {
            input.OnToggleMap -= Toggle;
            input.OnMenuCancel -= Close;
        }

        private void Toggle()
        {
            if (isOpen)
            {
                Close();
            }
            else if (Modal.TryOpen(input))
            {
                isOpen = true;
                if (!isBuilt)
                {
                    Build();
                }
                Refresh();
                SetVisible(true);
                AudioManager.Play(Sfx.UiClick);
            }
        }

        private void Close()
        {
            if (isOpen)
            {
                isOpen = false;
                SetVisible(false);
                Modal.Close(input);
            }
        }

        private void Update()
        {
            if (isOpen)
            {
                PlaceMarkers();
            }
        }

        private void Build()
        {
            isBuilt = true;
            MapZone[] found = FindObjectsByType<MapZone>(FindObjectsSortMode.None);
            if (found.Length == 0)
            {
                return;
            }
            Bounds total = WorldBounds(found[0]);
            foreach (MapZone zone in found)
            {
                total.Encapsulate(WorldBounds(zone));
            }
            worldCenter = new Vector2(total.center.x, total.center.z);
            Vector2 area = drawingArea.rect.size - Vector2.one * (padding * 2f);
            scale = Mathf.Min(area.x / total.size.x, area.y / total.size.z);

            // Backdrop first so the rooms Sombra walks through are inked on top of the silhouette.
            System.Array.Sort(found, (a, b) => b.IsBackdrop.CompareTo(a.IsBackdrop));
            foreach (MapZone zone in found)
            {
                zones.Add(CreateZone(zone));
            }
            foreach (ZoneGraphic graphic in zones)
            {
                if (graphic.label != null)
                {
                    graphic.label.transform.SetAsLastSibling();
                }
            }
            foreach (Door door in FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                doors.Add(new DoorGraphic { door = door, icon = CreateImage("Door", ToMap(door.transform.position), new Vector2(12f, 12f), 0f, doorSprite) });
            }
            objectiveMarker.SetAsLastSibling();
            playerMarker.SetAsLastSibling();
        }

        private static Bounds WorldBounds(MapZone zone) => zone.GetComponent<BoxCollider>().bounds;

        private ZoneGraphic CreateZone(MapZone zone)
        {
            var box = zone.GetComponent<BoxCollider>();
            Transform zoneTransform = zone.transform;
            Vector2 position = ToMap(zoneTransform.TransformPoint(box.center));
            Vector3 size = Vector3.Scale(box.size, zoneTransform.lossyScale);
            var graphic = new ZoneGraphic
            {
                zone = zone,
                fill = CreateImage(zone.name, position, new Vector2(size.x, size.z) * scale, -zoneTransform.eulerAngles.y, null)
            };
            if (!zone.DisplayName.IsEmpty)
            {
                var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.rectTransform.SetParent(drawingArea, false);
                label.rectTransform.anchoredPosition = position;
                label.rectTransform.sizeDelta = new Vector2(200f, 44f);
                label.fontSize = 15f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.1f, 0.08f, 0.06f);
                label.raycastTarget = false;
                graphic.label = label;
            }
            return graphic;
        }

        private Image CreateImage(string imageName, Vector2 position, Vector2 size, float rotation, Sprite sprite)
        {
            var image = new GameObject(imageName, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(drawingArea, false);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void Refresh()
        {
            titleLabel.text = title.Value;
            Objective objective = LevelFlowController.Instance != null ? LevelFlowController.Instance.Current : null;
            objectiveLabel.text = objective != null ? objective.text.Value : string.Empty;

            foreach (ZoneGraphic graphic in zones)
            {
                MapZone zone = graphic.zone;
                bool isDrawn = zone.IsDrawn;
                graphic.fill.enabled = isDrawn;
                graphic.fill.color = zone.IsBackdrop ? backdropColor : zone.IsRoute ? routeColor : zoneColor;
                if (graphic.label != null)
                {
                    graphic.label.enabled = isDrawn;
                    graphic.label.text = zone.DisplayName.Value;
                }
            }
            foreach (DoorGraphic graphic in doors)
            {
                Door door = graphic.door;
                graphic.icon.enabled = door.gameObject.activeInHierarchy && IsInsideDrawnZone(door.transform.position);
                graphic.icon.color = door.IsOpen ? openDoorColor : door.LockType == DoorLock.Mechanism ? mechanismDoorColor : lockedDoorColor;
            }
            PlaceMarkers();
        }

        private bool IsInsideDrawnZone(Vector3 worldPosition)
        {
            foreach (ZoneGraphic graphic in zones)
            {
                MapZone zone = graphic.zone;
                if (zone.IsBackdrop || !zone.IsDrawn)
                {
                    continue;
                }
                Bounds bounds = WorldBounds(zone);
                bounds.Expand(1f);
                worldPosition.y = bounds.center.y;
                if (bounds.Contains(worldPosition))
                {
                    return true;
                }
            }
            return false;
        }

        private void PlaceMarkers()
        {
            PlayerCharacter player = PlayerCharacter.Current;
            playerMarker.gameObject.SetActive(player != null);
            if (player != null)
            {
                playerMarker.anchoredPosition = ToMap(player.transform.position);
            }
            Transform target = LevelFlowController.Instance != null ? LevelFlowController.Instance.CurrentTarget : null;
            objectiveMarker.gameObject.SetActive(target != null);
            if (target != null)
            {
                objectiveMarker.anchoredPosition = ToMap(target.position);
                objectiveMarker.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f));
            }
        }

        // World X/Z to map pixels, north (+Z, away from the camera) up.
        private Vector2 ToMap(Vector3 world) => (new Vector2(world.x, world.z) - worldCenter) * scale;

        private void SetVisible(bool isVisible)
        {
            panel.alpha = isVisible ? 1f : 0f;
            panel.blocksRaycasts = isVisible;
        }
    }
}
