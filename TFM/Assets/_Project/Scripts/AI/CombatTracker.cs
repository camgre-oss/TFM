using System.Collections.Generic;
using UnityEngine;

namespace OurLiberty.AI
{
    // Knows which guards are currently after Sombra. The player state machine and the camera read it to
    // enter and leave combat, with a short calm period so a guard briefly losing sight does not flicker both.
    public static class CombatTracker
    {
        private const float CalmSeconds = 1.5f;

        private static readonly List<EnemyStateMachine> Engaged = new List<EnemyStateMachine>();
        private static float lastEngagedTime = float.NegativeInfinity;

        public static IReadOnlyList<EnemyStateMachine> EngagedEnemies => Engaged;
        public static bool IsActive => Engaged.Count > 0 || Time.time - lastEngagedTime < CalmSeconds;

        public static void SetEngaged(EnemyStateMachine enemy, bool isEngaged)
        {
            if (isEngaged)
            {
                if (!Engaged.Contains(enemy))
                {
                    Engaged.Add(enemy);
                }
            }
            else if (Engaged.Remove(enemy))
            {
                lastEngagedTime = Time.time;
            }
        }

        // Scene unload: drop the guard without starting the calm period in the next scene.
        public static void Forget(EnemyStateMachine enemy) => Engaged.Remove(enemy);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Engaged.Clear();
            lastEngagedTime = float.NegativeInfinity;
        }
    }
}
