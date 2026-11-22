using OurLiberty.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    internal static class UiSounds
    {
        // Every button under root (inactive pages included) clicks.
        public static void Attach(Component root)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
            }
        }
    }
}
