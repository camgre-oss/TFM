using System;
using System.Collections.Generic;
using OurLiberty.UI;
using UnityEngine;

namespace OurLiberty.Core
{
    [Serializable]
    public class Objective
    {
        [Tooltip("The objective is done once this flag is raised.")]
        public string completedByFlag;
        public LocalizedText text;
        [Tooltip("Optional: controls reminder shown when this objective starts.")]
        public LocalizedText hint;
        public Transform target;
    }

    [Serializable]
    public class FlagReaction
    {
        public string flag;
        [Tooltip("Active only once the flag is raised.")]
        public GameObject[] enableWhenRaised;
        [Tooltip("Active only until the flag is raised.")]
        public GameObject[] disableWhenRaised;
    }

    // Drives the level from world flags, inside one scene: the current objective is the first one whose
    // flag is still missing, and flag reactions swap level content (guards, routes, crowds) by decision.
    public class LevelFlowController : MonoBehaviour
    {
        [SerializeField] private List<Objective> objectives = new List<Objective>();
        [SerializeField] private List<FlagReaction> reactions = new List<FlagReaction>();

        private int currentIndex = -1;

        public static LevelFlowController Instance { get; private set; }

        public Objective Current => currentIndex >= 0 && currentIndex < objectives.Count ? objectives[currentIndex] : null;
        public Transform CurrentTarget => Current != null ? Current.target : null;

        private void Awake() => Instance = this;

        private void Start()
        {
            GameSession.Instance.OnFlagRaised += HandleFlagRaised;
            foreach (FlagReaction reaction in reactions)
            {
                Apply(reaction);
            }
            RefreshObjective();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (GameSession.Instance != null)
            {
                GameSession.Instance.OnFlagRaised -= HandleFlagRaised;
            }
        }

        private void HandleFlagRaised(string flag)
        {
            foreach (FlagReaction reaction in reactions)
            {
                if (reaction.flag == flag)
                {
                    Apply(reaction);
                }
            }
            RefreshObjective();
        }

        private static void Apply(FlagReaction reaction)
        {
            bool isRaised = GameSession.Instance.HasFlag(reaction.flag);
            foreach (GameObject target in reaction.enableWhenRaised)
            {
                target.SetActive(isRaised);
            }
            foreach (GameObject target in reaction.disableWhenRaised)
            {
                target.SetActive(!isRaised);
            }
        }

        private void RefreshObjective()
        {
            int next = objectives.FindIndex(objective => !GameSession.Instance.HasFlag(objective.completedByFlag));
            if (next < 0)
            {
                next = objectives.Count;
            }
            if (next == currentIndex)
            {
                return;
            }
            currentIndex = next;
            if (Hud.Instance == null)
            {
                return;
            }
            Hud.Instance.SetObjective(Current != null ? Current.text : default);
            if (Current != null && !Current.hint.IsEmpty)
            {
                Hud.Instance.Notify(Current.hint, 7f);
            }
        }
    }
}
