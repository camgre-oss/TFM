using System;
using System.Collections.Generic;
using OurLiberty.Core;
using OurLiberty.Interaction;
using OurLiberty.Player;
using UnityEngine;

namespace OurLiberty.Dialogue
{
    [Serializable]
    public class DialogueVariant
    {
        public string whenFlag;
        public DialogueData dialogue;
    }

    // NPC with a full conversation. The first variant whose flag is raised replaces the default one,
    // so what the prisoner or the contact say depends on the decision taken.
    public class NpcTalker : Interactable
    {
        [Header("Dialogue")]
        [SerializeField] private DialogueData defaultDialogue;
        [SerializeField] private List<DialogueVariant> variants = new List<DialogueVariant>();

        public override void Interact(PlayerCharacter player)
        {
            DialogueData dialogue = defaultDialogue;
            foreach (DialogueVariant variant in variants)
            {
                if (GameSession.Instance.HasFlag(variant.whenFlag))
                {
                    dialogue = variant.dialogue;
                    break;
                }
            }
            DialogueRunner.Instance.Begin(dialogue, transform);
        }
    }
}
