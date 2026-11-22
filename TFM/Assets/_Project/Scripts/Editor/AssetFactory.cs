using System.Collections.Generic;
using OurLiberty.AI;
using OurLiberty.Cameras;
using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Interaction;
using OurLiberty.Player;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OurLiberty.Editor
{
    // Shared assets of the demo: graybox materials, tuning data, sprite sets and prefabs.
    // Materials and prefabs are regenerated on every build; data assets are created once (see Kit.CreateOnce).
    internal static class AssetFactory
    {
        private const string Lit = "Universal Render Pipeline/Lit";
        private const string Fx = "OurLiberty/UnlitFx";
        private const string Characters = Kit.Root + "/ScriptableObjects/Characters";
        private const string Items = Kit.Root + "/ScriptableObjects/Items";

        public static void Build()
        {
            Materials();
            Data();
            Story.BuildDialogues();
            PlayerPrefab();
            EnemyPrefab("Enemy_Guard", "Guard", 1.05f, 2.05f);
            EnemyPrefab("Enemy_ExitWarden", "Warden", 1.7f, 2.45f);
            CameraRigPrefab();
            InteractablePrefabs();
            UiFactory.BuildGameplayUi();
            UiFactory.BuildMainMenuUi();
            AssetDatabase.SaveAssets();
        }

        // One flat colour per function, so the graybox reads at a glance: floors, walls, cover, interactables.
        private static void Materials()
        {
            Kit.EnsureFolder(Kit.Root + "/3D/Materials");
            Kit.MakeMaterial("Stone", Lit, new Color(0.42f, 0.42f, 0.45f));
            Kit.MakeMaterial("StoneDark", Lit, new Color(0.25f, 0.26f, 0.3f));
            Kit.MakeMaterial("FloorStone", Lit, new Color(0.34f, 0.32f, 0.31f));
            Kit.MakeMaterial("Wood", Lit, new Color(0.36f, 0.24f, 0.15f));
            Kit.MakeMaterial("Iron", Lit, new Color(0.15f, 0.15f, 0.17f), null, 0.5f);
            Kit.MakeMaterial("Earth", Lit, new Color(0.36f, 0.3f, 0.23f));
            Kit.MakeMaterial("Plaster", Lit, new Color(0.86f, 0.82f, 0.74f));
            Kit.MakeMaterial("Terracotta", Lit, new Color(0.62f, 0.3f, 0.2f));
            Kit.MakeMaterial("Cobble", Lit, new Color(0.4f, 0.37f, 0.34f));
            Kit.MakeMaterial("Foreground", Lit, new Color(0.05f, 0.05f, 0.06f));
            Kit.MakeMaterial("Silhouette", Lit, new Color(0.2f, 0.22f, 0.28f));
            Kit.MakeMaterial("Interactable", Lit, new Color(0.85f, 0.62f, 0.25f), null, 0.5f);
            Kit.MakeMaterial("Paper", Lit, new Color(0.9f, 0.85f, 0.7f));

            Material sprite = Kit.MakeMaterial("LitSprite", "OurLiberty/LitSprite", Color.white);
            sprite.SetFloat("_AmbientBoost", 1.4f);
            sprite.SetFloat("_WrapLighting", 1f);
            sprite.SetFloat("_FillLight", 0.4f);
            Kit.MakeMaterial("Fx_BlobShadow", Fx, Color.white, Texture("VFX/T_BlobShadow"));
            Kit.MakeMaterial("Fx_ScanRing", Fx, Color.white, Texture("VFX/T_ScanRing"));
            Kit.MakeMaterial("Fx_FloorArrow", Fx, new Color(1f, 0.82f, 0.25f, 0.85f), Texture("VFX/T_FloorArrow"));
            Kit.MakeMaterial("Fx_Slash", Fx, new Color(1.7f, 1.6f, 1.35f, 1f), Texture("VFX/T_Slash"));
            Kit.MakeMaterial("Fx_Spark", Fx, Color.white, Texture("VFX/T_HitSpark"));
            Kit.MakeMaterial("Fx_DawnSky", Fx, new Color(3.4f, 1.7f, 0.7f, 1f));
            Kit.MakeMaterial("Fx_BarBack", Fx, new Color(0.07f, 0.05f, 0.04f, 0.85f));
            Kit.MakeMaterial("Fx_BarFill", Fx, new Color(0.78f, 0.2f, 0.15f, 1f));
        }

        private static Texture2D Texture(string path) => Kit.Load<Texture2D>($"{Kit.Root}/{path}.png");

        private static void Data()
        {
            Kit.CreateOnce<InputReader>(Kit.Root + "/Input/InputReader.asset", reader =>
                Kit.Wire(reader, ("actions", Kit.Load<InputActionAsset>(Kit.Root + "/Input/OurLibertyControls.inputactions"))));

            Kit.CreateOnce<PlayerStats>(Characters + "/PlayerStats_Sombra.asset", _ => { });

            Kit.CreateOnce<EnemyProfile>(Characters + "/Enemy_Guard.asset", profile =>
                Kit.Wire(profile, ("displayName", new LocalizedText("Prison guard", "Guardia del penal"))));

            // Warden: tougher, longer reach, quicker recovery, parries and answers. Cannot be swept or interrupted.
            Kit.CreateOnce<EnemyProfile>(Characters + "/Enemy_ExitWarden.asset", profile => Kit.Wire(profile,
                ("displayName", new LocalizedText("Warden of the gate", "Responsable de la salida")),
                ("maxHealth", 120f), ("damage", 25f), ("armor", 0.2f), ("sweepResistance", SweepResistance.High),
                ("chaseSpeed", 3.4f), ("visionRange", 14f), ("visionHalfAngle", 180f),
                ("attackRange", 2.2f), ("attackDepth", 1.1f), ("attackBox", new Vector3(2.8f, 1.7f, 2f)),
                ("attackWindup", 0.7f), ("attackRecovery", 0.4f), ("attackCooldown", 0.7f), ("blockChance", 0.4f)));

            Item("MetalFragment", ItemKind.KeyItem, "Metal fragment", "Fragmento metálico",
                "A bent sliver of iron. Thin enough to work a crude lock.", "Una astilla de hierro doblada. Lo bastante fina para forzar una cerradura tosca.");
            Item("BlockKeys", ItemKind.KeyItem, "Block keys", "Llaves del bloque",
                "A heavy ring of keys. It opens the prisoner block.", "Un pesado aro de llaves. Abre el bloque de prisioneros.");
            Item("ShortBlade", ItemKind.KeyItem, "Sombra's short blade", "Arma corta de Sombra",
                "Left click attack · Right click block · Q sweep · Alt dodge", "Clic izq. atacar · Clic der. defender · Q barrido · Alt esquivar");
            Item("Bandage", ItemKind.Bandage, "Bandage", "Vendaje",
                "Press R to recover part of your health.", "Pulsa R para recuperar parte de la salud.");

            foreach ((string character, string folder) in new[]
                     {
                         ("Sombra", "Sombra"), ("Guard", "Guards"), ("Warden", "Guards"), ("Soldier", "Guards"), ("Prisoner", "NPCs"),
                         ("Tomas", "NPCs"), ("CitizenA", "NPCs"), ("CitizenB", "NPCs"), ("Ines", "NPCs")
                     })
            {
                string prefix = $"{Kit.Root}/2D/Characters/{folder}/{character}";
                Kit.CreateOnce<SpriteSet>($"{Characters}/Sprites_{character}.asset", set => Kit.Wire(set,
                    ("idle", Directional(prefix, "idle")), ("walk", Directional(prefix, "walk")),
                    ("attack", Frames(prefix + "_side_attack")),
                    ("block", First(prefix + "_side_block")), ("hurt", First(prefix + "_side_hurt")), ("defeated", First(prefix + "_side_defeated"))));
            }
        }

        private static void Item(string name, ItemKind kind, string en, string es, string descriptionEn, string descriptionEs)
        {
            Kit.CreateOnce<ItemData>($"{Items}/Item_{name}.asset", item => Kit.Wire(item,
                ("id", "item." + name), ("kind", kind), ("displayName", new LocalizedText(en, es)),
                ("description", new LocalizedText(descriptionEn, descriptionEs))));
        }

        public static ItemData LoadItem(string name) => Kit.Load<ItemData>($"{Items}/Item_{name}.asset");
        public static SpriteSet LoadSprites(string character) => Kit.Load<SpriteSet>($"{Characters}/Sprites_{character}.asset");
        public static InputReader LoadInput() => Kit.Load<InputReader>(Kit.Root + "/Input/InputReader.asset");

        private static DirectionalFrames Directional(string prefix, string animation) => new DirectionalFrames
        {
            side = Frames($"{prefix}_side_{animation}"),
            back = Frames($"{prefix}_back_{animation}"),
            front = Frames($"{prefix}_front_{animation}")
        };

        private static Sprite[] Frames(string prefix)
        {
            var frames = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                var frame = AssetDatabase.LoadAssetAtPath<Sprite>($"{prefix}_{i}.png");
                if (frame == null)
                {
                    return frames.ToArray();
                }
                frames.Add(frame);
            }
        }

        private static Sprite First(string prefix) => AssetDatabase.LoadAssetAtPath<Sprite>(prefix + "_0.png");

        // Sprite child plus a soft contact shadow that pins the feet to the floor (reads the depth position).
        public static CharacterSprite AddCharacterVisual(GameObject root, string character, float footstepVolume)
        {
            SpriteSet set = LoadSprites(character);
            var spriteRenderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            spriteRenderer.transform.SetParent(root.transform, false);
            spriteRenderer.sharedMaterial = Kit.Mat("LitSprite");
            spriteRenderer.sprite = set.Idle.side[0];
            spriteRenderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            spriteRenderer.receiveShadows = true;
            float width = spriteRenderer.sprite.bounds.size.x;
            Kit.Quad("ContactShadow", root.transform, new Vector3(0f, 0.03f, 0f), new Vector2(width * 0.95f, width * 0.45f), Kit.Mat("Fx_BlobShadow"));
            return Kit.Wire(root.AddComponent<CharacterSprite>(),
                ("spriteRenderer", spriteRenderer), ("sprites", set), ("footstepVolume", footstepVolume));
        }

        private static void PlayerPrefab()
        {
            var root = new GameObject("Player_Sombra") { tag = "Player", layer = Kit.Layer(Kit.PlayerLayer) };
            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.5f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.8f, 0f);
            controller.stepOffset = 0.3f;
            // The listener lives on Sombra, not on the distant camera, so positional sounds pan around him.
            root.AddComponent<AudioListener>();

            CharacterSprite sprite = AddCharacterVisual(root, "Sombra", 0.7f);
            var health = root.AddComponent<Health>();
            var states = root.AddComponent<PlayerStateMachine>();
            var movement = root.AddComponent<PlayerMovement>();
            var combat = root.AddComponent<PlayerCombat>();
            var interactor = root.AddComponent<PlayerInteractor>();
            var flash = root.AddComponent<DamageFlash>();
            var scan = root.AddComponent<ScanPulse>();
            var player = root.AddComponent<PlayerCharacter>();
            GameObject ring = Kit.Quad("ScanRing", root.transform, new Vector3(0f, 0.06f, 0f), Vector2.one, Kit.Mat("Fx_ScanRing"));

            Kit.Wire(player, ("input", LoadInput()), ("stats", Kit.Load<PlayerStats>(Characters + "/PlayerStats_Sombra.asset")),
                ("states", states), ("movement", movement), ("combat", combat), ("health", health), ("sprite", sprite));
            Kit.Wire(movement, ("player", player));
            Kit.Wire(combat, ("player", player), ("enemyLayers", Kit.Mask(Kit.EnemyLayer)));
            Kit.Wire(interactor, ("player", player), ("interactableLayers", Kit.Mask(Kit.InteractableLayer)));
            Kit.Wire(flash, ("health", health), ("sprite", sprite), ("numberColor", new Color(1f, 0.42f, 0.36f)));
            Kit.Wire(scan, ("player", player), ("ring", ring.GetComponent<MeshRenderer>()), ("interactableLayers", Kit.Mask(Kit.InteractableLayer)));
            Kit.SavePrefab(root, "Characters/Player_Sombra");
        }

        private static void EnemyPrefab(string prefabName, string character, float barWidth, float labelHeight)
        {
            var profile = Kit.Load<EnemyProfile>($"{Characters}/{prefabName}.asset");
            var root = new GameObject(prefabName) { layer = Kit.Layer(Kit.EnemyLayer) };
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.6f;
            agent.speed = profile.ChaseSpeed;
            agent.acceleration = 24f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 0.05f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var body = root.AddComponent<CapsuleCollider>();
            body.height = 1.6f;
            body.radius = 0.35f;
            body.center = new Vector3(0f, 0.8f, 0f);

            CharacterSprite sprite = AddCharacterVisual(root, character, 1f);
            var health = root.AddComponent<Health>();
            var flash = Kit.Wire(root.AddComponent<DamageFlash>(), ("health", health), ("sprite", sprite), ("numberHeight", labelHeight - 0.2f));

            var label = new GameObject("AlertLabel").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, labelHeight + 0.35f, 0f);
            label.rectTransform.sizeDelta = new Vector2(2f, 1f);
            label.fontSize = 8f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.75f, 0.25f);
            label.text = "!";

            Transform bar = Kit.Group("HealthBar", root.transform);
            bar.localPosition = new Vector3(0f, labelHeight, 0f);
            Kit.Quad("Back", bar, Vector3.zero, new Vector2(barWidth + 0.08f, 0.2f), Kit.Mat("Fx_BarBack"), false);
            GameObject fill = Kit.Quad("Fill", bar, new Vector3(0f, 0f, -0.01f), new Vector2(barWidth, 0.12f), Kit.Mat("Fx_BarFill"), false);
            Kit.Wire(root.AddComponent<EnemyHealthBar>(), ("health", health), ("bar", bar), ("fill", fill.transform));

            Kit.Wire(root.AddComponent<EnemyStateMachine>(), ("profile", profile), ("health", health), ("sprite", sprite),
                ("flash", flash), ("alertLabel", label),
                ("sightBlockers", Kit.Mask(Kit.EnvironmentLayer)), ("playerLayers", Kit.Mask(Kit.PlayerLayer)));
            Kit.SavePrefab(root, "Characters/" + prefabName);
        }

        private static void CameraRigPrefab()
        {
            var rig = new GameObject("CameraRig");
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.transform.SetParent(rig.transform, false);
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 260f;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            // FXAA instead of MSAA: almost free, and enough for flat-coloured blocks and pixel art.
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.9f);

            CinemachineCamera exploration = FollowCamera("ExplorationCamera", rig.transform, 16f, 0f, 11.5f, 40f, true);
            exploration.Priority = 10;
            CinemachineCamera combat = FollowCamera("CombatCamera", rig.transform, 17f, 0f, 15f, 44f, false);
            Transform anchor = Kit.Group("DialogueAnchor", rig.transform);
            // Looks down a little and aims low, so both speakers sit above the dialogue box and the one
            // further back is not hidden behind the other.
            CinemachineCamera dialogue = FollowCamera("DialogueCamera", rig.transform, 18f, 0f, 8.5f, 34f, false);
            dialogue.GetComponent<CinemachinePositionComposer>().TargetOffset = new Vector3(0f, 0.3f, 0f);
            dialogue.Follow = anchor;

            var impulse = rig.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
            impulse.ImpulseDefinition.ImpulseDuration = 0.2f;
            impulse.DefaultVelocity = new Vector3(0.3f, -0.25f, 0f);

            var volume = new GameObject("DialogueDepthOfField").AddComponent<Volume>();
            volume.transform.SetParent(rig.transform, false);
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = Profile("DialogueDepthOfField", profile =>
            {
                var depthOfField = profile.Add<DepthOfField>(true);
                depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
                depthOfField.gaussianStart.Override(10f);
                depthOfField.gaussianEnd.Override(20f);
            });

            Kit.Wire(rig.AddComponent<CameraRig>(), ("explorationCamera", exploration), ("combatCamera", combat),
                ("dialogueCamera", dialogue), ("dialogueAnchor", anchor), ("impulse", impulse), ("dialogueVolume", volume));
            Kit.SavePrefab(rig, "Environment/CameraRig");
        }

        // Fixed-angle 2.5D framing: the rotation never changes at runtime, the composer only slides the camera.
        // Exploration cameras add a dead zone (small steps do not move the frame) and look ahead of the movement.
        public static CinemachineCamera FollowCamera(string name, Transform parent, float pitch, float yaw, float distance,
            float fieldOfView, bool isExploration)
        {
            var virtualCamera = new GameObject(name).AddComponent<CinemachineCamera>();
            virtualCamera.transform.SetParent(parent, false);
            virtualCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            LensSettings lens = virtualCamera.Lens;
            lens.FieldOfView = fieldOfView;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 260f;
            virtualCamera.Lens = lens;
            virtualCamera.Priority = 0;

            var composer = virtualCamera.gameObject.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = distance;
            composer.TargetOffset = new Vector3(0f, 1.1f, 0f);
            composer.Damping = new Vector3(0.5f, 0.4f, 0.5f);
            ScreenComposerSettings composition = composer.Composition;
            composition.DeadZone.Enabled = isExploration;
            composition.DeadZone.Size = new Vector2(0.12f, 0.16f);
            composer.Composition = composition;
            LookaheadSettings lookahead = composer.Lookahead;
            lookahead.Enabled = isExploration;
            lookahead.Time = 0.35f;
            lookahead.Smoothing = 8f;
            lookahead.IgnoreY = true;
            composer.Lookahead = lookahead;
            virtualCamera.gameObject.AddComponent<CinemachineImpulseListener>();
            return virtualCamera;
        }

        // Static shot for one-shot reveals.
        public static CinemachineCamera FixedCamera(string name, Transform parent, Vector3 position, Vector3 euler, float fieldOfView)
        {
            var virtualCamera = new GameObject(name).AddComponent<CinemachineCamera>();
            virtualCamera.transform.SetParent(parent, false);
            virtualCamera.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
            LensSettings lens = virtualCamera.Lens;
            lens.FieldOfView = fieldOfView;
            lens.FarClipPlane = 260f;
            virtualCamera.Lens = lens;
            virtualCamera.Priority = 0;
            return virtualCamera;
        }

        // Created once, like the other tuning assets: grade the look in the inspector and it survives rebuilds.
        public static VolumeProfile Profile(string name, System.Action<VolumeProfile> fill)
        {
            string path = $"{Kit.Root}/Settings/VP_{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null)
            {
                return profile;
            }
            Kit.EnsureFolder(Kit.Root + "/Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (VolumeComponent component in profile.components)
            {
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void InteractablePrefabs()
        {
            GameObject pickup = InteractableRoot("Pickup", new Vector3(1.2f, 1.2f, 1.2f), 0.6f, out Transform pickupAnchor);
            GameObject item = Kit.Primitive(PrimitiveType.Cube, "Visual", pickup.transform, new Vector3(0f, 0.12f, 0f),
                new Vector3(0.36f, 0.2f, 0.26f), Kit.Mat("Interactable"), false, false);
            Kit.Wire(pickup.AddComponent<Pickup>(), ("verb", new LocalizedText("Pick up", "Recoger")), ("promptAnchor", pickupAnchor),
                ("highlightRenderers", new[] { item.GetComponent<Renderer>() }));
            Kit.SavePrefab(pickup, "Interactables/Pickup");

            GameObject document = InteractableRoot("Document", new Vector3(1.2f, 1.2f, 1.2f), 0.5f, out Transform documentAnchor);
            GameObject paper = Kit.Primitive(PrimitiveType.Cube, "Paper", document.transform, new Vector3(0f, 0.02f, 0f),
                new Vector3(0.34f, 0.03f, 0.44f), Kit.Mat("Paper"), false, false);
            Kit.Wire(document.AddComponent<LoreDocument>(), ("verb", new LocalizedText("Read", "Leer")), ("promptAnchor", documentAnchor),
                ("highlightRenderers", new[] { paper.GetComponent<Renderer>() }));
            Kit.SavePrefab(document, "Interactables/Document");

            // Wall lever: built facing -Z (toward the camera); rotate the instance to mount it on side walls.
            GameObject lever = InteractableRoot("Lever", new Vector3(1.6f, 2f, 1.8f), 1.7f, out Transform leverAnchor);
            GameObject plate = Kit.Primitive(PrimitiveType.Cube, "Plate", lever.transform, new Vector3(0f, 1.1f, 0f),
                new Vector3(0.45f, 0.75f, 0.15f), Kit.Mat("Iron"), false, false);
            Transform pivot = Kit.Group("HandlePivot", lever.transform);
            pivot.localPosition = new Vector3(0f, 1.1f, -0.12f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, 40f);
            GameObject handle = Kit.Primitive(PrimitiveType.Cube, "Handle", pivot, new Vector3(0f, 0.32f, 0f),
                new Vector3(0.09f, 0.64f, 0.09f), Kit.Mat("Interactable"), false, false);
            Kit.Wire(lever.AddComponent<Lever>(), ("verb", new LocalizedText("Pull", "Accionar")), ("promptAnchor", leverAnchor),
                ("handle", pivot), ("highlightRenderers", new[] { handle.GetComponent<Renderer>(), plate.GetComponent<Renderer>() }));
            Kit.SavePrefab(lever, "Interactables/Lever");
        }

        // Root on the Interactable layer with a trigger box the player's reach query finds.
        public static GameObject InteractableRoot(string name, Vector3 triggerSize, float anchorHeight, out Transform anchor)
        {
            var root = new GameObject(name) { layer = Kit.Layer(Kit.InteractableLayer) };
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = triggerSize;
            trigger.center = new Vector3(0f, triggerSize.y * 0.5f, 0f);
            anchor = Kit.Group("PromptAnchor", root.transform);
            anchor.localPosition = new Vector3(0f, anchorHeight, 0f);
            return root;
        }
    }
}
