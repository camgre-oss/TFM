using System.Collections;
using OurLiberty.Core;
using OurLiberty.Player;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Interaction
{
    // One-shot mechanism: raises a flag (which opens the doors listening to it) and stays pulled.
    public class Lever : Interactable
    {
        [Header("Lever")]
        [SerializeField] private string flagOnPull = Flags.CourtyardOpened;
        [SerializeField] private Transform handle;
        [SerializeField] private Vector3 pulledEuler = new Vector3(0f, 0f, -40f);
        [SerializeField] private LocalizedText pulledMessage;

        public override void Interact(PlayerCharacter player)
        {
            MarkUsedUp();
            GameSession.Instance.RaiseFlag(flagOnPull);
            Hud.Instance?.Notify(pulledMessage);
            AudioManager.Play(Sfx.Lever, transform.position);
            StartCoroutine(Pull());
        }

        protected override void RestoreUsedUp() => handle.localRotation = Quaternion.Euler(pulledEuler);

        private IEnumerator Pull()
        {
            Quaternion from = handle.localRotation;
            Quaternion to = Quaternion.Euler(pulledEuler);
            for (float elapsed = 0f; elapsed < 0.35f; elapsed += Time.deltaTime)
            {
                handle.localRotation = Quaternion.Slerp(from, to, elapsed / 0.35f);
                yield return null;
            }
            handle.localRotation = to;
        }
    }
}
