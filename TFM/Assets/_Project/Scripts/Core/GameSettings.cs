using System;
using UnityEngine;

namespace OurLiberty.Core
{
    public enum Setting
    {
        MasterVolume,
        MusicVolume,
        SfxVolume,
        DialogueVolume,
        CameraShake,
        SubtitleOpacity
    }

    // Options that persist between sessions (PlayerPrefs). All sliders are 0..1.
    public static class GameSettings
    {
        private const string QualityKey = "settings.quality";

        private static readonly float[] Defaults = { 1f, 0.7f, 1f, 1f, 1f, 0.9f };
        private static readonly float[] Values = (float[])Defaults.Clone();

        public static event Action OnChanged;

        public static float Get(Setting setting) => Values[(int)setting];

        public static void Set(Setting setting, float value)
        {
            Values[(int)setting] = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Key(setting), Values[(int)setting]);
            Apply();
        }

        public static int Quality
        {
            get => QualitySettings.GetQualityLevel();
            set
            {
                int level = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(level, true);
                PlayerPrefs.SetInt(QualityKey, level);
                OnChanged?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            for (int i = 0; i < Values.Length; i++)
            {
                Values[i] = PlayerPrefs.GetFloat(Key((Setting)i), Defaults[i]);
            }
            if (PlayerPrefs.HasKey(QualityKey))
            {
                QualitySettings.SetQualityLevel(PlayerPrefs.GetInt(QualityKey), true);
            }
            Apply();
        }

        private static string Key(Setting setting) => "settings." + setting;

        private static void Apply()
        {
            AudioListener.volume = Get(Setting.MasterVolume);
            OnChanged?.Invoke();
        }
    }
}
