using System.Collections;
using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Interaction
{
    // "Instinto de Sombra" (Tab): a ring sweeps the floor around Sombra; every interactable it reaches glows
    // for a few seconds and the HUD shows the distance to the current objective.
    public class ScanPulse : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private Renderer ring;
        [SerializeField] private LayerMask interactableLayers;
        [SerializeField, Min(1f)] private float radius = 12f;
        [SerializeField, Min(0.05f)] private float expandSeconds = 0.6f;
        [SerializeField, Min(0f)] private float revealSeconds = 4f;
        [SerializeField, Min(0f)] private float cooldown = 1.5f;
        [SerializeField] private Color ringColor = new Color(1f, 0.6f, 0.2f);

        private readonly Collider[] found = new Collider[48];
        private MaterialPropertyBlock propertyBlock;
        private float readyTime;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            ring.gameObject.SetActive(false);
            // The ring stays where the pulse started instead of following Sombra.
            ring.transform.SetParent(null, true);
        }

        private void OnEnable() => player.Input.OnScan += Scan;
        private void OnDisable() => player.Input.OnScan -= Scan;

        private void OnDestroy()
        {
            if (ring != null)
            {
                Destroy(ring.gameObject);
            }
        }

        private void Scan()
        {
            if (Time.time < readyTime || !player.States.IsFree)
            {
                return;
            }
            readyTime = Time.time + cooldown;
            AudioManager.Play(Sfx.Scan);
            Hud.Instance?.ShowObjectiveDistance(revealSeconds);
            StartCoroutine(Expand());
        }

        private IEnumerator Expand()
        {
            Vector3 origin = player.transform.position;
            ring.transform.position = origin + Vector3.up * 0.06f;
            ring.gameObject.SetActive(true);
            int count = Physics.OverlapSphereNonAlloc(origin, radius, found, interactableLayers, QueryTriggerInteraction.Collide);

            for (float elapsed = 0f; elapsed < expandSeconds; elapsed += Time.deltaTime)
            {
                float progress = elapsed / expandSeconds;
                float reach = radius * progress;
                ring.transform.localScale = new Vector3(reach * 2f, reach * 2f, 1f);
                Color color = ringColor;
                color.a = 1f - progress;
                propertyBlock.SetColor(BaseColorId, color);
                ring.SetPropertyBlock(propertyBlock);

                // Each object lights up as the ring passes over it.
                for (int i = 0; i < count; i++)
                {
                    if (found[i] != null && (found[i].transform.position - origin).sqrMagnitude <= reach * reach)
                    {
                        found[i].GetComponentInParent<IInteractable>()?.Reveal(revealSeconds);
                        found[i] = null;
                    }
                }
                yield return null;
            }
            ring.gameObject.SetActive(false);
        }
    }
}
