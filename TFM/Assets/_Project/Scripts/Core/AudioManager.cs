using System;
using UnityEngine;

namespace OurLiberty.Core
{
    public enum Sfx
    {
        Footstep,
        Slash,
        Hit,
        Block,
        Hurt,
        Dodge,
        Sweep,
        Pickup,
        Heal,
        Door,
        Lever,
        Alert,
        Defeat,
        UiClick,
        Scan
    }

    [Serializable]
    public struct SfxEntry
    {
        public Sfx id;
        [Tooltip("One is picked at random on each play.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume;
    }

    // One per scene: a looping ambience bed plus a small pool of voices for one-shots.
    // Positional sounds are heard from the listener on Sombra, so off-screen guards can be located by ear.
    public class AudioManager : MonoBehaviour
    {
        private const int VoiceCount = 10;

        [SerializeField] private SfxEntry[] entries;
        [SerializeField] private AudioClip ambience;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.6f;
        [SerializeField, Min(1f)] private float hearingDistance = 20f;

        private static AudioManager instance;

        private readonly SfxEntry[] lookup = new SfxEntry[Enum.GetValues(typeof(Sfx)).Length];
        private AudioSource[] voices;
        private AudioSource ambienceSource;
        private int nextVoice;

        private void Awake()
        {
            instance = this;
            foreach (SfxEntry entry in entries)
            {
                lookup[(int)entry.id] = entry;
            }
            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var voiceObject = new GameObject("Voice");
                voiceObject.transform.SetParent(transform, false);
                voices[i] = voiceObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].rolloffMode = AudioRolloffMode.Linear;
                voices[i].minDistance = 2f;
                voices[i].maxDistance = hearingDistance;
            }
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.clip = ambience;
            ambienceSource.loop = true;
        }

        private void OnEnable()
        {
            GameSettings.OnChanged += ApplyVolume;
            ApplyVolume();
            if (ambience != null)
            {
                ambienceSource.Play();
            }
        }

        private void OnDisable() => GameSettings.OnChanged -= ApplyVolume;

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        public static void Play(Sfx id, float volumeScale = 1f)
        {
            if (instance != null)
            {
                instance.PlayVoice(id, Vector3.zero, false, volumeScale);
            }
        }

        public static void Play(Sfx id, Vector3 position, float volumeScale = 1f)
        {
            if (instance != null)
            {
                instance.PlayVoice(id, position, true, volumeScale);
            }
        }

        private void PlayVoice(Sfx id, Vector3 position, bool isPositional, float volumeScale)
        {
            SfxEntry entry = lookup[(int)id];
            if (entry.clips == null || entry.clips.Length == 0)
            {
                return;
            }
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoiceCount;
            voice.transform.position = position;
            voice.spatialBlend = isPositional ? 1f : 0f;
            voice.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            voice.clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
            voice.volume = entry.volume * volumeScale * GameSettings.Get(Setting.SfxVolume);
            voice.Play();
        }

        private void ApplyVolume() => ambienceSource.volume = ambienceVolume * GameSettings.Get(Setting.MusicVolume);
    }
}
