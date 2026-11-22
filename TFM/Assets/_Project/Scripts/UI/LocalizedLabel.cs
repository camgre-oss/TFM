using OurLiberty.Core;
using TMPro;
using UnityEngine;

namespace OurLiberty.UI
{
    // Fixed UI text in both languages; updates live when the language changes.
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private LocalizedText text;

        private void OnEnable()
        {
            Localization.OnChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => Localization.OnChanged -= Refresh;

        private void Refresh() => GetComponent<TMP_Text>().text = text.Value;
    }
}
