using System;
using System.Collections.Generic;
using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.Dialogue
{
    [Serializable]
    public class DialogueOption
    {
        [Tooltip("Position on the cross: Up = W, Down = S, Left = A, Right = D.")]
        public DialogueDirection direction;
        public LocalizedText text;
        [Tooltip("Line to jump to. -1 ends the conversation.")]
        public int nextLine = -1;
        [Tooltip("Optional: world flag raised when chosen (this is how decisions reach the level).")]
        public string raiseFlag;
    }

    [Serializable]
    public class DialogueLine
    {
        public LocalizedText speaker;
        public Color speakerColor = new Color(0.56f, 0.23f, 0.2f);
        public LocalizedText text;
        [Tooltip("Up to four choices. Empty = Space continues.")]
        public List<DialogueOption> options = new List<DialogueOption>();
        [Tooltip("Without options: line that follows. -1 = the next one in the list.")]
        public int nextLine = -1;
        [Tooltip("Without options: the conversation ends after this line.")]
        public bool isLast;
        [Tooltip("Optional: world flag raised when this line is shown.")]
        public string raiseFlag;
    }

    [CreateAssetMenu(fileName = "Dialogue_", menuName = "Our Liberty/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        public IReadOnlyList<DialogueLine> Lines => lines;
    }
}
