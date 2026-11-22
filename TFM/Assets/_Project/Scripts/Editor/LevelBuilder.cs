using System.Collections.Generic;
using OurLiberty.AI;
using OurLiberty.Cameras;
using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Dialogue;
using OurLiberty.Interaction;
using OurLiberty.Map;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace OurLiberty.Editor
{
    // Per-scene toolbox for the graybox builders: creates the scene with its shared systems, then offers
    // one call per level piece (guard, door, pickup, NPC, camera volume, map zone...).
    // Convention: floors at y = 0, the camera looks along +Z, so the side facing -Z is left open (cutaway).
    internal class LevelBuilder
    {
        private readonly Scene scene;
        private readonly string sceneName;

        public readonly Transform Geometry;
        public readonly Transform Gameplay;
        public readonly Transform Zones;
        public readonly Transform Cameras;
        public readonly GameObject Player;

        private readonly LevelFlowController flow;
        private readonly List<Objective> objectives = new List<Objective>();
        private readonly List<FlagReaction> reactions = new List<FlagReaction>();

        public LevelBuilder(string sceneName, LocalizedText mapTitle, Vector3 spawn, string ambienceClip)
        {
            this.sceneName = sceneName;
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Geometry = Kit.Group("Geometry");
            Gameplay = Kit.Group("Gameplay");
            Zones = Kit.Group("Zones");
            Cameras = Kit.Group("Cameras");

            GameObject rig = Kit.Spawn("Environment/CameraRig", null, Vector3.zero);
            Player = Kit.Spawn("Characters/Player_Sombra", null, spawn);
            // Start the editor camera where the game camera will settle, so the first frame is already framed.
            rig.transform.Find("Main Camera").position = spawn + new Vector3(0f, 4.3f, -11f);
            rig.transform.Find("Main Camera").rotation = Quaternion.Euler(16f, 0f, 0f);

            GameObject ui = Kit.Spawn("UI/UI_Gameplay", null, Vector3.zero);
            Kit.Wire(ui.GetComponentInChildren<ActiveMapController>(true), ("title", mapTitle));
            UiFactory.CreateEventSystem();

            var systems = new GameObject("Systems");
            flow = systems.AddComponent<LevelFlowController>();
            Kit.Wire(systems.AddComponent<DialogueRunner>(), ("input", AssetFactory.LoadInput()),
                ("view", ui.GetComponentInChildren<UI.DialogueView>(true)));
            Kit.Wire(systems.AddComponent<DecisionManager>(),
                ("freedMessage", new LocalizedText(
                    "The cells swing open. The prisoners pour into the corridors and the alarm bell starts to ring.",
                    "Las celdas se abren. Los presos inundan los corredores y empieza a sonar la campana de alarma.")),
                ("abandonedMessage", new LocalizedText("You leave the cells locked behind you.", "Dejas las celdas cerradas a tus espaldas.")));
            Kit.Wire(systems.AddComponent<CombatFx>(), ("slashMaterial", Kit.Mat("Fx_Slash")), ("sparkMaterial", Kit.Mat("Fx_Spark")));
            AddAudio(systems, ambienceClip);
        }

        public static void AddAudio(GameObject host, string ambienceClip)
        {
            var entries = new List<SfxEntry>
            {
                Sound(Sfx.Footstep, 0.5f, "footstep_0", "footstep_1", "footstep_2"), Sound(Sfx.Slash, 0.7f, "slash"),
                Sound(Sfx.Hit, 1f, "hit"), Sound(Sfx.Block, 0.9f, "block"), Sound(Sfx.Hurt, 0.9f, "hurt"), Sound(Sfx.Dodge, 0.7f, "dodge"),
                Sound(Sfx.Sweep, 0.8f, "sweep"), Sound(Sfx.Pickup, 0.8f, "pickup"), Sound(Sfx.Heal, 0.8f, "heal"), Sound(Sfx.Door, 0.9f, "door"),
                Sound(Sfx.Lever, 0.9f, "lever"), Sound(Sfx.Alert, 0.8f, "alert"), Sound(Sfx.Defeat, 0.9f, "defeat"),
                Sound(Sfx.UiClick, 0.6f, "ui_click"), Sound(Sfx.Scan, 0.7f, "scan")
            };
            AudioClip ambience = ambienceClip == null ? null : Kit.Load<AudioClip>($"{Kit.Root}/Audio/Music/{ambienceClip}.wav");
            Kit.Wire(host.AddComponent<AudioManager>(), ("entries", entries), ("ambience", ambience));
        }

        private static SfxEntry Sound(Sfx id, float volume, params string[] files)
        {
            var clips = new AudioClip[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                clips[i] = Kit.Load<AudioClip>($"{Kit.Root}/Audio/SFX/{files[i]}.wav");
            }
            return new SfxEntry { id = id, clips = clips, volume = volume };
        }

        // Sun (the only shadow caster), three-colour ambient, fog and the grading volume.
        public void Lighting(Color sunColor, float sunIntensity, Vector3 sunEuler, Color skyAmbient, Color horizonAmbient, Color groundAmbient,
            Color fogColor, float fogDensity, VolumeProfile grading)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(sunEuler);
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.ambientEquatorColor = horizonAmbient;
            RenderSettings.ambientGroundColor = groundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            var volume = new GameObject("GradingVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = grading;
            var camera = Object.FindFirstObjectByType<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = fogColor;
        }

        public void Objective(string completedByFlag, string en, string es, Transform target, string hintEn = null, string hintEs = null)
        {
            objectives.Add(new Objective
            {
                completedByFlag = completedByFlag,
                text = new LocalizedText(en, es),
                hint = new LocalizedText(hintEn, hintEs),
                target = target
            });
        }

        public void Reaction(string flag, GameObject[] enableWhenRaised, GameObject[] disableWhenRaised)
        {
            reactions.Add(new FlagReaction { flag = flag, enableWhenRaised = enableWhenRaised, disableWhenRaised = disableWhenRaised });
        }

        // Bakes the NavMesh from the Environment colliders, wires the level flow and saves the scene.
        public string Finish()
        {
            Kit.Wire(flow, ("objectives", objectives), ("reactions", reactions));

            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = Kit.Mask(Kit.EnvironmentLayer);
            surface.BuildNavMesh();
            string folder = $"{Kit.Root}/Scenes/{sceneName}";
            Kit.EnsureFolder(folder);
            AssetDatabase.DeleteAsset(folder + "/NavMesh.asset");
            AssetDatabase.CreateAsset(surface.navMeshData, folder + "/NavMesh.asset");

            string path = $"{Kit.Root}/Scenes/{sceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        public Transform Marker(string name, Vector3 position)
        {
            Transform marker = Kit.Group("Target_" + name, Zones);
            marker.position = position;
            return marker;
        }

        public EnemyStateMachine Enemy(string prefab, string id, Vector3 position, float postFacingX, Transform parent = null, params Vector3[] patrol)
        {
            GameObject enemy = Kit.Spawn("Characters/" + prefab, parent != null ? parent : Gameplay, position, $"{prefab}_{id}");
            var points = new Transform[patrol.Length];
            for (int i = 0; i < patrol.Length; i++)
            {
                points[i] = Kit.Group($"Patrol_{id}_{i}", Zones);
                points[i].position = patrol[i];
            }
            return Kit.Wire(enemy.GetComponent<EnemyStateMachine>(), ("persistentId", "enemy." + id), ("patrolPoints", points), ("postFacingX", postFacingX));
        }

        public Pickup Pickup(string id, Vector3 position, string item, string flagOnPickup = "", int amount = 1)
        {
            GameObject pickup = Kit.Spawn("Interactables/Pickup", Gameplay, position, "Pickup_" + id);
            return Kit.Wire(pickup.GetComponent<Pickup>(), ("persistentId", "pickup." + id), ("item", AssetFactory.LoadItem(item)),
                ("flagOnPickup", flagOnPickup), ("amount", amount));
        }

        public LoreDocument Document(string id, Vector3 position, (LocalizedText title, LocalizedText body) content)
        {
            GameObject document = Kit.Spawn("Interactables/Document", Gameplay, position, "Document_" + id);
            return Kit.Wire(document.GetComponent<LoreDocument>(), ("title", content.title), ("body", content.body));
        }

        public Lever Lever(string id, Vector3 position, float yaw, string flagOnPull, string requiredFlag, string nameEn, string nameEs, string messageEn, string messageEs)
        {
            GameObject lever = Kit.Spawn("Interactables/Lever", Gameplay, position, "Lever_" + id);
            lever.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return Kit.Wire(lever.GetComponent<Lever>(), ("persistentId", "lever." + id), ("flagOnPull", flagOnPull), ("requiredFlag", requiredFlag),
                ("displayName", new LocalizedText(nameEn, nameEs)), ("pulledMessage", new LocalizedText(messageEn, messageEs)));
        }

        // Door built across X (yaw 0) or across Z (yaw 90). The leaf sinks into the floor when it opens.
        // key = item name for locked doors; openOnFlag makes it a mechanism door.
        public Door Door(string id, Vector3 position, float width, float height, float yaw, bool hasBars, string nameEn, string nameEs,
            string key = null, bool consumesKey = false, string openOnFlag = "", string flagOnOpen = "", LocalizedText lockedMessage = default)
        {
            GameObject root = AssetFactory.InteractableRoot("Door_" + id, new Vector3(width + 0.4f, height, 2.6f), height * 0.6f, out Transform anchor);
            root.transform.SetParent(Geometry, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            Transform leaf = Kit.Group("Leaf", root.transform);
            leaf.gameObject.layer = Kit.Layer(Kit.EnvironmentLayer);
            var blocker = leaf.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(width, height, 0.25f);
            blocker.center = new Vector3(0f, height * 0.5f, 0f);
            // Left out of the bake so the doorway is walkable once open; carved out while closed.
            leaf.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var obstacle = leaf.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.size = blocker.size;
            obstacle.center = blocker.center;

            var renderers = new List<Renderer>();
            if (hasBars)
            {
                renderers.AddRange(Bars(leaf, -width * 0.5f, width * 0.5f, 0f, height, false));
            }
            else
            {
                renderers.Add(Kit.Primitive(PrimitiveType.Cube, "Panel", leaf, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(width, height, 0.2f), Kit.Mat("Wood"), false, false).GetComponent<Renderer>());
            }

            DoorLock lockType = key != null ? DoorLock.Item : openOnFlag.Length > 0 ? DoorLock.Mechanism : DoorLock.None;
            LocalizedText verb = lockType == DoorLock.Item ? new LocalizedText("Unlock", "Abrir cerradura")
                : lockType == DoorLock.Mechanism ? new LocalizedText("Examine", "Examinar") : new LocalizedText("Open", "Abrir");
            return Kit.Wire(root.AddComponent<Door>(), ("persistentId", "door." + id), ("verb", verb), ("displayName", new LocalizedText(nameEn, nameEs)),
                ("promptAnchor", anchor), ("highlightRenderers", renderers), ("lockType", lockType),
                ("key", key != null ? AssetFactory.LoadItem(key) : null), ("consumesKey", consumesKey), ("openOnFlag", openOnFlag),
                ("flagOnOpen", flagOnOpen), ("leaf", leaf), ("openOffset", new Vector3(0f, -height - 0.2f, 0f)), ("lockedMessage", lockedMessage));
        }

        // Row of iron bars along local X. Visual only: the caller adds one collider for the whole run.
        // Bars on a door leaf must not be static, or batching would freeze them in place.
        public static List<Renderer> Bars(Transform parent, float fromX, float toX, float z, float height, bool isStatic)
        {
            var bars = new List<Renderer>();
            Material iron = Kit.Mat("Iron");
            int count = Mathf.Max(2, Mathf.RoundToInt((toX - fromX) / 0.32f));
            for (int i = 0; i <= count; i++)
            {
                float x = Mathf.Lerp(fromX, toX, i / (float)count);
                bars.Add(Kit.Primitive(PrimitiveType.Cube, "Bar", parent, new Vector3(x, height * 0.5f, z), new Vector3(0.06f, height, 0.06f), iron, false, isStatic).GetComponent<Renderer>());
            }
            foreach (float y in new[] { 0.15f, height * 0.55f, height - 0.1f })
            {
                bars.Add(Kit.Primitive(PrimitiveType.Cube, "Rail", parent, new Vector3((fromX + toX) * 0.5f, y, z), new Vector3(toX - fromX, 0.07f, 0.07f), iron, false, isStatic).GetComponent<Renderer>());
            }
            return bars;
        }

        // Fixed barred wall along X: see-through for the camera, solid for Sombra and for the guards' sight.
        public void BarsWall(float fromX, float toX, float z, float height)
        {
            Transform wall = Kit.Group("BarsWall", Geometry);
            Bars(wall, fromX, toX, z, height, true);
            Kit.Barrier(wall, fromX, z, toX, z);
        }

        private GameObject Character(string name, string character, Vector3 position, Transform parent, float footstepVolume)
        {
            var root = new GameObject(name) { layer = Kit.Layer(Kit.InteractableLayer) };
            root.transform.SetParent(parent != null ? parent : Gameplay, false);
            root.transform.position = position;
            var reach = root.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 1.5f;
            reach.center = new Vector3(0f, 0.9f, 0f);
            AssetFactory.AddCharacterVisual(root, character, footstepVolume);
            Transform anchor = Kit.Group("PromptAnchor", root.transform);
            anchor.localPosition = new Vector3(0f, 1.7f, 0f);
            return root;
        }

        public NpcTalker Talker(string id, string character, Vector3 position, string nameEn, string nameEs, string dialogue,
            Transform parent = null, params (string flag, string dialogue)[] variants)
        {
            GameObject root = Character("Npc_" + id, character, position, parent, 0f);
            var list = new List<DialogueVariant>();
            foreach ((string flag, string variant) in variants)
            {
                list.Add(new DialogueVariant { whenFlag = flag, dialogue = Story.Load(variant) });
            }
            return Kit.Wire(root.AddComponent<NpcTalker>(), ("verb", new LocalizedText("Talk", "Hablar")), ("displayName", new LocalizedText(nameEn, nameEs)),
                ("promptAnchor", root.transform.Find("PromptAnchor")), ("highlightRenderers", new[] { root.GetComponentInChildren<Renderer>() }),
                ("defaultDialogue", Story.Load(dialogue)), ("variants", list));
        }

        public AmbientNpc Ambient(string id, string character, Vector3 position, string nameEn, string nameEs, Transform parent = null, params LocalizedText[] lines)
        {
            GameObject root = Character("Npc_" + id, character, position, parent, 0.25f);
            var bubble = new GameObject("Bubble").AddComponent<TextMeshPro>();
            bubble.transform.SetParent(root.transform, false);
            bubble.transform.localPosition = new Vector3(0f, 2f, 0f);
            bubble.rectTransform.pivot = new Vector2(0.5f, 0f);
            bubble.rectTransform.sizeDelta = new Vector2(5f, 2f);
            bubble.fontSize = 2.5f;
            bubble.alignment = TextAlignmentOptions.Bottom;
            bubble.color = new Color(0.91f, 0.86f, 0.75f);
            return Kit.Wire(root.AddComponent<AmbientNpc>(), ("verb", new LocalizedText("Listen", "Escuchar")),
                ("promptAnchor", root.transform.Find("PromptAnchor")), ("highlightRenderers", new[] { root.GetComponentInChildren<Renderer>() }),
                ("speakerName", new LocalizedText(nameEn, nameEs)), ("lines", lines), ("bubble", bubble));
        }

        public void Walk(AmbientNpc npc, float speed, params Vector3[] route)
        {
            var points = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                points[i] = Kit.Group($"{npc.name}_Point_{i}", Zones);
                points[i].position = route[i];
            }
            Kit.Wire(npc.gameObject.AddComponent<PatrolWalker>(), ("sprite", npc.GetComponent<CharacterSprite>()), ("points", points), ("speed", speed));
        }

        // Room or wing on the active map. Backdrop zones are the silhouette of the whole building.
        public void MapZone(string id, float centerX, float centerZ, float sizeX, float sizeZ, string nameEn = null, string nameEs = null,
            float yaw = 0f, bool isBackdrop = false, string routeFlag = "")
        {
            var box = new GameObject("MapZone_" + id) { layer = 2 }.AddComponent<BoxCollider>();
            box.transform.SetParent(Zones, false);
            box.transform.SetPositionAndRotation(new Vector3(centerX, 1.5f, centerZ), Quaternion.Euler(0f, yaw, 0f));
            box.size = new Vector3(sizeX, 3f, sizeZ);
            box.isTrigger = true;
            Kit.Wire(box.gameObject.AddComponent<MapZone>(), ("zoneId", "zone." + id), ("displayName", new LocalizedText(nameEn, nameEs)),
                ("isBackdrop", isBackdrop), ("routeFlag", routeFlag));
        }

        // Framing live while Sombra is inside the box (floor rectangle given by its corners).
        public void CameraZone(string name, float minX, float maxX, float minZ, float maxZ, float pitch, float distance, float fieldOfView)
        {
            BoxCollider trigger = Kit.Trigger("CameraZone_" + name, Zones, new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, 3f, maxZ - minZ));
            CinemachineCamera camera = AssetFactory.FollowCamera("ZoneCamera_" + name, Cameras, pitch, 0f, distance, fieldOfView, true);
            camera.Follow = Player.transform;
            Kit.Wire(trigger.gameObject.AddComponent<CameraZoneTrigger>(), ("zoneCamera", camera));
        }

        // One-shot establishing shot from a fixed camera.
        public void Reveal(string id, Vector3 triggerCenter, Vector3 triggerSize, Vector3 cameraPosition, Vector3 cameraEuler, float fieldOfView,
            float holdSeconds, string requiredFlag = "")
        {
            BoxCollider trigger = Kit.Trigger("Reveal_" + id, Zones, triggerCenter, triggerSize);
            CinemachineCamera camera = AssetFactory.FixedCamera("RevealCamera_" + id, Cameras, cameraPosition, cameraEuler, fieldOfView);
            Kit.Wire(trigger.gameObject.AddComponent<CameraZoneTrigger>(), ("zoneCamera", camera), ("holdSeconds", holdSeconds),
                ("revealId", "reveal." + id), ("requiredFlag", requiredFlag));
        }

        // Walk-through checkpoint (trigger), or flag-driven when saveOnFlag is given. Respawn is at position.
        public void Checkpoint(string id, Vector3 position, Vector3 triggerSize, string saveOnFlag = "")
        {
            GameObject host = saveOnFlag.Length > 0 ? Kit.Group("Checkpoint_" + id, Zones).gameObject : Kit.Trigger("Checkpoint_" + id, Zones, position, triggerSize).gameObject;
            host.transform.position = position;
            Kit.Wire(host.AddComponent<Checkpoint>(), ("checkpointId", "checkpoint." + id), ("saveOnFlag", saveOnFlag));
        }

        public void Torch(float x, float y, float z, Color color, float intensity = 2.4f, float range = 8f)
        {
            Light light = Kit.PointLight("Torch", Geometry, new Vector3(x, y, z), color, intensity, range);
            Kit.Primitive(PrimitiveType.Cube, "Bracket", light.transform, new Vector3(0f, -0.3f, 0f), new Vector3(0.12f, 0.4f, 0.12f), Kit.Mat("Wood"), false);
        }

        // Diegetic floor marker: chevrons pointing where the route continues (yaw 0 = into the screen).
        public void FloorArrow(float x, float z, float yaw = 0f)
        {
            Kit.Quad("FloorArrow", Geometry, new Vector3(x, 0.03f, z), new Vector2(1.2f, 1.2f), Kit.Mat("Fx_FloorArrow"), true, yaw);
        }

        // Foreground plane between the camera and the playable strip: dark columns crossing the lens.
        public void ForegroundColumns(float z, params float[] xs)
        {
            foreach (float x in xs)
            {
                Kit.Block("Foreground_Column", Geometry, new Vector3(x, 3f, z), new Vector3(0.7f, 6f, 0.7f), Kit.Mat("Foreground"), 0f, false);
            }
        }
    }
}
