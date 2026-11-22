using UnityEngine;

namespace OurLiberty.Core
{
    // Holds the last checkpoint as a JSON snapshot of the world state, so a respawn restores keys,
    // weapon, decision and defeated guards exactly as they were when the checkpoint was reached.
    public class CheckpointManager
    {
        private string stateJson;

        public string Id { get; private set; }
        public string SceneName { get; private set; }
        public Vector3 Position { get; private set; }
        public bool HasCheckpoint => stateJson != null;

        public void Save(string id, string sceneName, Vector3 position, WorldState state)
        {
            Id = id;
            SceneName = sceneName;
            Position = position;
            stateJson = JsonUtility.ToJson(state);
        }

        public WorldState RestoreState() => JsonUtility.FromJson<WorldState>(stateJson);

        public void Clear()
        {
            Id = null;
            SceneName = null;
            stateJson = null;
        }
    }
}
