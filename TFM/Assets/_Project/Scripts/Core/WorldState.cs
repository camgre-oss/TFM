using System;
using System.Collections.Generic;

namespace OurLiberty.Core
{
    // Progress flags shared by doors, objectives, dialogue variants, the map and checkpoints.
    public static class Flags
    {
        public const string CellEscaped = "flag.cell_escaped";
        public const string KeysTaken = "flag.keys_taken";
        public const string PrisonersFreed = "decision.freed";
        public const string PrisonersAbandoned = "decision.abandoned";
        // Raised once the freed prisoners have left their cells.
        public const string PrisonersGone = "decision.prisoners_gone";
        // Raised last, when the consequences of either choice are in place (checkpoint, way forward).
        public const string DecisionMade = "decision.made";
        public const string WeaponRecovered = "flag.weapon_recovered";
        public const string CourtyardOpened = "flag.courtyard_opened";
        public const string BossDefeated = "flag.boss_defeated";
        public const string ExitOpened = "flag.exit_opened";
        public const string ReachedQuito = "flag.reached_quito";
        public const string ContactReached = "flag.contact_reached";
        public const string DemoComplete = "flag.demo_complete";
    }

    // Everything a checkpoint restores. Plain lists so it round-trips through JsonUtility.
    [Serializable]
    public class WorldState
    {
        public List<string> flags = new List<string>();
        public List<string> items = new List<string>();
        public List<string> revealedZones = new List<string>();
        public int bandages;
    }
}
