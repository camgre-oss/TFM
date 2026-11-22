using System;
using UnityEngine;

namespace OurLiberty.Core
{
    public enum Language
    {
        English,
        Spanish
    }

    // Every player-facing string is authored in both languages, next to each other.
    // A third language is one more field here and one more case in Value.
    [Serializable]
    public struct LocalizedText
    {
        [TextArea(1, 4)] public string en;
        [TextArea(1, 4)] public string es;

        public LocalizedText(string en, string es)
        {
            this.en = en;
            this.es = es;
        }

        public bool IsEmpty => string.IsNullOrEmpty(en) && string.IsNullOrEmpty(es);

        public string Value => Localization.Current == Language.Spanish && !string.IsNullOrEmpty(es) ? es : en;

        public override string ToString() => Value;
    }

    public static class Localization
    {
        private const string PrefKey = "settings.language";

        private static bool isLoaded;
        private static Language current;

        public static event Action OnChanged;

        public static Language Current
        {
            get
            {
                if (!isLoaded)
                {
                    Language systemDefault = Application.systemLanguage == SystemLanguage.Spanish ? Language.Spanish : Language.English;
                    current = (Language)PlayerPrefs.GetInt(PrefKey, (int)systemDefault);
                    isLoaded = true;
                }
                return current;
            }
            set
            {
                if (isLoaded && current == value)
                {
                    return;
                }
                current = value;
                isLoaded = true;
                PlayerPrefs.SetInt(PrefKey, (int)value);
                OnChanged?.Invoke();
            }
        }
    }
}
