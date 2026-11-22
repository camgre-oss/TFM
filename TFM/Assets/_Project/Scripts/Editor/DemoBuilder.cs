using System;
using System.Collections.Generic;
using System.Reflection;
using OurLiberty.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace OurLiberty.Editor
{
    // Regenerates the whole graybox slice: project settings, art import settings, materials, data, prefabs and
    // the three scenes, then checks that nothing was left unwired.
    // Menu: Our Liberty > Build Demo.  Headless: Unity -batchmode -projectPath TFM -executeMethod OurLiberty.Editor.DemoBuilder.BuildAll -quit
    // Scenes, prefabs and materials are overwritten; data assets (stats, dialogue, sprite sets) are only created if missing.
    public static class DemoBuilder
    {
        private const string ImportMarker = "ourliberty-import-1";

        private static readonly string[] Layers = { Kit.PlayerLayer, Kit.EnemyLayer, Kit.InteractableLayer, Kit.EnvironmentLayer };

        [MenuItem("Our Liberty/Build Demo")]
        private static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                BuildAll();
            }
        }

        public static void BuildAll()
        {
            ApplyProjectSettings();
            ImportArt();
            AssetFactory.Build();
            string[] scenes = { BuildMainMenu(), PrisonSceneBuilder.Build(), QuitoSceneBuilder.Build() };
            EditorBuildSettings.scenes = Array.ConvertAll(scenes, path => new EditorBuildSettingsScene(path, true));
            AssetDatabase.SaveAssets();
            Validate(scenes);
            EditorSceneManager.OpenScene(scenes[1]);
            Debug.Log("Our Liberty: demo built and validated.");
        }

        // Low-end friendly defaults (GDD minimum: DirectX 11 GPU with 2 GB at 720p30). Every value changed here
        // is listed with its original in docs/MEMORY.md so it can be reverted by hand.
        [MenuItem("Our Liberty/Apply Project Settings")]
        public static void ApplyProjectSettings()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            foreach (string layer in Layers)
            {
                for (int slot = 6; slot < layers.arraySize && LayerMask.NameToLayer(layer) < 0; slot++)
                {
                    SerializedProperty entry = layers.GetArrayElementAtIndex(slot);
                    if (string.IsNullOrEmpty(entry.stringValue))
                    {
                        entry.stringValue = layer;
                        tagManager.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            // Sombra slips past guards instead of being body-blocked; interactables are found by queries only.
            int interactable = Kit.Layer(Kit.InteractableLayer);
            Physics.IgnoreLayerCollision(Kit.Layer(Kit.PlayerLayer), Kit.Layer(Kit.EnemyLayer), true);
            foreach (string layer in Layers)
            {
                Physics.IgnoreLayerCollision(interactable, Kit.Layer(layer), true);
            }

            var pipeline = Kit.Load<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.shadowDistance = 40f;
            pipeline.shadowCascadeCount = 2;
            pipeline.msaaSampleCount = 1;
            EditorUtility.SetDirty(pipeline);
            foreach (ScriptableRendererFeature feature in Kit.Load<UniversalRendererData>("Assets/Settings/PC_Renderer.asset").rendererFeatures)
            {
                if (feature != null && feature.name.Contains("AmbientOcclusion"))
                {
                    feature.SetActive(false);
                    EditorUtility.SetDirty(feature);
                }
            }
            int current = QualitySettings.GetQualityLevel();
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.vSyncCount = 1;
            }
            QualitySettings.SetQualityLevel(current, false);

            PlayerSettings.productName = "Our Liberty";
            PlayerSettings.companyName = "Our Liberty TFM";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 });
        }

        // First-time import settings for the placeholder art. Marked in the .meta so later manual changes stick.
        private static void ImportArt()
        {
            AssetDatabase.Refresh();
            string[] folders = { Kit.Root + "/2D", Kit.Root + "/UI", Kit.Root + "/VFX" };
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.userData == ImportMarker)
                {
                    continue;
                }
                bool isCharacter = path.Contains("/2D/");
                bool isSprite = isCharacter || path.Contains("/UI/");
                importer.textureType = isSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = !isSprite;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = isCharacter ? FilterMode.Point : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (isSprite)
                {
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spritePixelsPerUnit = isCharacter ? 32f : 100f;
                    settings.spriteAlignment = (int)(isCharacter ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    bool isNineSlice = path.Contains("PanelFrame") || path.Contains("KeyCap");
                    settings.spriteBorder = isNineSlice ? new Vector4(16f, 16f, 16f, 16f) : Vector4.zero;
                    importer.SetTextureSettings(settings);
                }
                importer.userData = ImportMarker;
                importer.SaveAndReimport();
            }
        }

        private static string BuildMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.075f, 0.06f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 3f, -14f), Quaternion.Euler(4f, 0f, 0f));

            // Backdrop: the prison silhouette (rotunda, two wings, perimeter) against a dawn glow.
            Transform backdrop = Kit.Group("Backdrop");
            Material silhouette = Kit.Mat("Silhouette");
            Kit.Primitive(PrimitiveType.Cylinder, "Rotunda", backdrop, new Vector3(0f, 3f, 14f), new Vector3(9f, 3f, 9f), silhouette, false);
            Kit.Primitive(PrimitiveType.Sphere, "Dome", backdrop, new Vector3(0f, 6f, 14f), new Vector3(8f, 6f, 8f), silhouette, false);
            Kit.Block("WingWest", backdrop, new Vector3(-17f, 2.2f, 15f), new Vector3(26f, 4.4f, 6f), silhouette, 8f, false);
            Kit.Block("WingEast", backdrop, new Vector3(17f, 2.2f, 15f), new Vector3(26f, 4.4f, 6f), silhouette, -8f, false);
            Kit.Block("Perimeter", backdrop, new Vector3(0f, 1f, 8f), new Vector3(70f, 2f, 0.8f), Kit.Mat("StoneDark"), 0f, false);
            Kit.PointLight("DawnGlow", backdrop, new Vector3(0f, 5f, 24f), new Color(1f, 0.62f, 0.3f), 30f, 40f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.7f, 0.45f);
            sun.intensity = 0.5f;
            sun.transform.rotation = Quaternion.Euler(10f, -160f, 0f);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.13f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogDensity = 0.03f;

            Kit.Spawn("UI/UI_MainMenu", null, Vector3.zero);
            UiFactory.CreateEventSystem();
            LevelBuilder.AddAudio(new GameObject("Audio"), "amb_prison_loop");

            string path = $"{Kit.Root}/Scenes/{GameSession.MainMenuScene}.unity";
            Kit.EnsureFolder(Kit.Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // Fails the build if any project component in the scenes has a missing script or an unassigned
        // object reference. Fields whose tooltip starts with "Optional" are allowed to be empty.
        private static void Validate(string[] scenes)
        {
            var problems = new List<string>();
            foreach (string path in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Debug.Log($"[Build] {scene.name}: {UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length} renderers, "
                    + $"{UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} lights, "
                    + $"{UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length} colliders");
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                        {
                            problems.Add($"{scene.name}: missing script on {child.name}");
                        }
                        foreach (MonoBehaviour behaviour in child.GetComponents<MonoBehaviour>())
                        {
                            if (behaviour != null && behaviour.GetType().Namespace?.StartsWith("OurLiberty") == true)
                            {
                                CollectNullReferences(scene.name, behaviour, problems);
                            }
                        }
                    }
                }
            }
            if (problems.Count > 0)
            {
                throw new InvalidOperationException("Demo validation failed:\n" + string.Join("\n", problems));
            }
        }

        private static void CollectNullReferences(string sceneName, MonoBehaviour behaviour, List<string> problems)
        {
            SerializedProperty property = new SerializedObject(behaviour).GetIterator();
            while (property.NextVisible(true))
            {
                bool isEmptyReference = property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null;
                if (isEmptyReference && property.name != "m_Script" && !IsOptional(behaviour.GetType(), property.propertyPath))
                {
                    problems.Add($"{sceneName}: {behaviour.name} ({behaviour.GetType().Name}).{property.propertyPath} is not assigned");
                }
            }
        }

        // Walks the serialized path (skipping array plumbing) and looks for an "Optional" tooltip on any field along it.
        private static bool IsOptional(Type type, string propertyPath)
        {
            foreach (string part in propertyPath.Replace(".Array.data[", "[").Split('.'))
            {
                string fieldName = part.Contains("[") ? part.Substring(0, part.IndexOf('[')) : part;
                FieldInfo field = null;
                for (Type owner = type; owner != null && field == null; owner = owner.BaseType)
                {
                    field = owner.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                }
                if (field == null)
                {
                    return false;
                }
                var tooltip = field.GetCustomAttribute<TooltipAttribute>();
                if (tooltip != null && tooltip.tooltip.StartsWith("Optional"))
                {
                    return true;
                }
                type = field.FieldType;
                if (type.IsArray)
                {
                    type = type.GetElementType();
                }
                else if (type.IsGenericType)
                {
                    type = type.GetGenericArguments()[0];
                }
            }
            return false;
        }
    }
}
