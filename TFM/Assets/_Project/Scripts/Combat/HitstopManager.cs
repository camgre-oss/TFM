using UnityEngine;

namespace OurLiberty.Combat
{
    // Single owner of Time.timeScale: impact freezes (hitstop) and menu pauses both go through here,
    // so a hitstop ending never unpauses a menu and closing a menu never cuts a hitstop short.
    public static class HitstopManager
    {
        private static float freezeUntil;

        public static bool IsPaused { get; private set; }

        public static void Freeze(float seconds)
        {
            freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + seconds);
            Apply();
        }

        public static void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
            Apply();
        }

        // Called every frame by GameSession.
        public static void Tick()
        {
            if (freezeUntil > 0f && Time.unscaledTime >= freezeUntil)
            {
                freezeUntil = 0f;
                Apply();
            }
        }

        public static void Reset()
        {
            freezeUntil = 0f;
            IsPaused = false;
            Apply();
        }

        private static void Apply() => Time.timeScale = IsPaused || freezeUntil > 0f ? 0f : 1f;
    }
}
