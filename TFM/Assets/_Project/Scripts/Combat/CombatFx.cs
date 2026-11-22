using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace OurLiberty.Combat
{
    // Pooled impact feedback: slash arcs, hit sparks and floating damage numbers.
    // Everything is created once in Awake; playing an effect allocates nothing.
    public class CombatFx : MonoBehaviour
    {
        private class Effect
        {
            public Transform transform;
            public MeshRenderer quad;
            public TextMeshPro label;
            public Vector3 origin;
            public Vector3 scale;
            public float start;
            public float duration;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Material slashMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField, Min(1)] private int poolSize = 10;
        [SerializeField, Min(0.01f)] private float slashSeconds = 0.16f;
        [SerializeField, Min(0.01f)] private float sparkSeconds = 0.14f;
        [SerializeField, Min(0.01f)] private float numberSeconds = 0.9f;
        [SerializeField] private float numberRise = 1.2f;

        private Effect[] slashes;
        private Effect[] sparks;
        private Effect[] numbers;
        private MaterialPropertyBlock propertyBlock;
        private Transform cameraTransform;

        public static CombatFx Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            propertyBlock = new MaterialPropertyBlock();
            Mesh quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            slashes = new Effect[poolSize];
            sparks = new Effect[poolSize];
            numbers = new Effect[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                slashes[i] = CreateQuad("Slash", quadMesh, slashMaterial);
                sparks[i] = CreateQuad("Spark", quadMesh, sparkMaterial);
                numbers[i] = CreateNumber();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Slash(Vector3 position, float directionX, float size)
        {
            Begin(Oldest(slashes), position, new Vector3(directionX < 0f ? -size : size, size * 0.5f, 1f), slashSeconds);
        }

        public void Spark(Vector3 position, Color color)
        {
            Effect spark = Oldest(sparks);
            propertyBlock.SetColor(BaseColorId, color);
            spark.quad.SetPropertyBlock(propertyBlock);
            Begin(spark, position, Vector3.one * 0.8f, sparkSeconds);
        }

        public void ShowNumber(Vector3 position, float amount, Color color)
        {
            Effect number = Oldest(numbers);
            number.label.SetText("{0}", Mathf.CeilToInt(amount));
            number.label.color = color;
            Begin(number, position + Vector3.right * Random.Range(-0.25f, 0.25f), Vector3.one, numberSeconds);
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return;
                }
                cameraTransform = mainCamera.transform;
            }
            Animate(slashes);
            Animate(sparks);
            Animate(numbers);
        }

        private void Animate(Effect[] pool)
        {
            foreach (Effect effect in pool)
            {
                if (!effect.transform.gameObject.activeSelf)
                {
                    continue;
                }
                float progress = (Time.time - effect.start) / effect.duration;
                if (progress >= 1f)
                {
                    effect.transform.gameObject.SetActive(false);
                    continue;
                }
                effect.transform.rotation = cameraTransform.rotation;
                if (effect.label != null)
                {
                    effect.transform.position = effect.origin + Vector3.up * (numberRise * progress);
                    effect.label.alpha = 1f - progress * progress;
                }
                else
                {
                    effect.transform.localScale = effect.scale * Mathf.Lerp(0.75f, 1.2f, progress);
                }
            }
        }

        private static void Begin(Effect effect, Vector3 position, Vector3 scale, float duration)
        {
            effect.origin = position;
            effect.scale = scale;
            effect.start = Time.time;
            effect.duration = duration;
            effect.transform.position = position;
            effect.transform.localScale = scale;
            effect.transform.gameObject.SetActive(true);
        }

        // Inactive entries have the oldest start time, so they are reused first.
        private static Effect Oldest(Effect[] pool)
        {
            Effect oldest = pool[0];
            foreach (Effect effect in pool)
            {
                if (!effect.transform.gameObject.activeSelf)
                {
                    return effect;
                }
                if (effect.start < oldest.start)
                {
                    oldest = effect;
                }
            }
            return oldest;
        }

        private Effect CreateQuad(string effectName, Mesh mesh, Material material)
        {
            var quadObject = new GameObject(effectName, typeof(MeshFilter), typeof(MeshRenderer));
            quadObject.transform.SetParent(transform, false);
            quadObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var quad = quadObject.GetComponent<MeshRenderer>();
            quad.sharedMaterial = material;
            quad.shadowCastingMode = ShadowCastingMode.Off;
            quad.receiveShadows = false;
            quadObject.SetActive(false);
            return new Effect { transform = quadObject.transform, quad = quad };
        }

        private Effect CreateNumber()
        {
            var label = new GameObject("DamageNumber").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.fontSize = 7f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(26, 20, 16, 255);
            label.gameObject.SetActive(false);
            return new Effect { transform = label.transform, label = label };
        }
    }
}
