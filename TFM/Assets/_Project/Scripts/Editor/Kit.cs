using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OurLiberty.Editor
{
    // Helpers shared by the demo builders: serialized-field wiring, asset access and graybox primitives.
    // Assets are always fetched by path at the point of use: opening a new scene unloads unreferenced assets,
    // so references cached across scenes would silently serialize as null.
    internal static class Kit
    {
        public const string Root = "Assets/_Project";
        public const string EnvironmentLayer = "Environment";
        public const string PlayerLayer = "Player";
        public const string EnemyLayer = "Enemy";
        public const string InteractableLayer = "Interactable";

        public static T Wire<T>(T target, params (string field, object value)[] fields) where T : Object
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null)
                {
                    throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");
                }
                Assign(property, value);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null:
                    property.objectReferenceValue = null;
                    break;
                case Object reference:
                    property.objectReferenceValue = reference;
                    break;
                case string text:
                    property.stringValue = text;
                    break;
                case bool flag:
                    property.boolValue = flag;
                    break;
                case int number when property.propertyType == SerializedPropertyType.Float:
                    property.floatValue = number;
                    break;
                case int number:
                    property.intValue = number;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case Enum choice:
                    property.intValue = Convert.ToInt32(choice);
                    break;
                case LayerMask mask:
                    property.intValue = mask.value;
                    break;
                case IList list when property.isArray:
                    property.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Assign(property.GetArrayElementAtIndex(i), list[i]);
                    }
                    break;
                default:
                    // Colors, vectors and serializable structs or classes (LocalizedText, Objective...).
                    property.boxedValue = value;
                    break;
            }
        }

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace(Path.DirectorySeparatorChar, '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new FileNotFoundException($"Missing {typeof(T).Name}: {path}");
            }
            return asset;
        }

        // Data assets are created once and never overwritten, so tuning done in the inspector survives rebuilds.
        public static T CreateOnce<T>(string path, Action<T> initialize) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            EnsureFolder(Path.GetDirectoryName(path).Replace(Path.DirectorySeparatorChar, '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            initialize(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static Material Mat(string name) => Load<Material>($"{Root}/3D/Materials/M_{name}.mat");
        public static GameObject Prefab(string path) => Load<GameObject>($"{Root}/Prefabs/{path}.prefab");
        public static Sprite LoadSprite(string path) => Load<Sprite>($"{Root}/{path}.png");

        public static Material MakeMaterial(string name, string shaderName, Color color, Texture texture = null, float smoothness = 0.1f)
        {
            string path = $"{Root}/3D/Materials/M_{name}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader not found: {shaderName}");
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        public static GameObject SavePrefab(GameObject source, string path)
        {
            string assetPath = $"{Root}/Prefabs/{path}.prefab";
            EnsureFolder(Path.GetDirectoryName(assetPath).Replace(Path.DirectorySeparatorChar, '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, assetPath);
            Object.DestroyImmediate(source);
            return prefab;
        }

        public static GameObject Spawn(string prefabPath, Transform parent, Vector3 position, string name = null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(prefabPath), parent);
            instance.transform.position = position;
            if (name != null)
            {
                instance.name = name;
            }
            return instance;
        }

        public static Transform Group(string name, Transform parent = null)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        public static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0)
            {
                throw new InvalidOperationException($"Layer '{name}' is missing.");
            }
            return layer;
        }

        public static LayerMask Mask(params string[] layers) => LayerMask.GetMask(layers);

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, bool hasCollider = true, bool isStatic = true)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            primitive.layer = Layer(EnvironmentLayer);
            primitive.transform.SetParent(parent, false);
            primitive.transform.localPosition = position;
            primitive.transform.localScale = scale;
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!hasCollider)
            {
                Object.DestroyImmediate(primitive.GetComponent<Collider>());
            }
            if (isStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(primitive, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
            return primitive;
        }

        public static GameObject Block(string name, Transform parent, Vector3 center, Vector3 size, Material material,
            float yaw = 0f, bool hasCollider = true)
        {
            GameObject block = Primitive(PrimitiveType.Cube, name, parent, center, size, material, hasCollider);
            block.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return block;
        }

        // Walkable slab whose top face is at y = 0.
        public static GameObject Floor(string name, Transform parent, float minX, float maxX, float minZ, float maxZ, Material material)
        {
            return Block(name, parent, new Vector3((minX + maxX) * 0.5f, -0.25f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, 0.5f, maxZ - minZ), material);
        }

        // Wall between two floor points, standing on y = 0.
        public static GameObject Wall(Transform parent, float x1, float z1, float x2, float z2, float height, Material material, float thickness = 0.4f)
        {
            var delta = new Vector2(x2 - x1, z2 - z1);
            return Block("Wall", parent, new Vector3((x1 + x2) * 0.5f, height * 0.5f, (z1 + z2) * 0.5f),
                new Vector3(delta.magnitude + thickness, height, thickness), material, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        // Invisible wall: keeps Sombra inside the cutaway side that faces the camera.
        public static void Barrier(Transform parent, float x1, float z1, float x2, float z2)
        {
            GameObject barrier = Wall(parent, x1, z1, x2, z2, 3f, null, 0.3f);
            barrier.name = "Barrier";
            Object.DestroyImmediate(barrier.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(barrier.GetComponent<MeshFilter>());
        }

        // Flat quad lying on the floor (contact shadows, scan ring, arrows) or facing -Z when upright.
        public static GameObject Quad(string name, Transform parent, Vector3 position, Vector2 size, Material material, bool isFlat = true, float yaw = 0f)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = position;
            quad.transform.localRotation = Quaternion.Euler(isFlat ? 90f : 0f, yaw, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad;
        }

        // Point lights never cast shadows: only the sun does, which keeps the slice cheap on low-end GPUs.
        public static Light PointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        // Box trigger on the Ignore Raycast layer, centred on the floor point given.
        public static BoxCollider Trigger(string name, Transform parent, Vector3 floorCenter, Vector3 size)
        {
            var box = new GameObject(name) { layer = 2 }.AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.localPosition = floorCenter;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            box.isTrigger = true;
            return box;
        }
    }
}
