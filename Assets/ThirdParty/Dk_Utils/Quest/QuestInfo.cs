using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.EditorTools;

namespace Dk_Utils.Quests 
{
    [System.Serializable]
    public class QuestInfo {
        public string QuestName;
        [TextArea] public string Description;
        [TextArea] public string Objective;

        public Sprite Icon;
        public string QuestID; // Unique identifier for the quest

        [SerializeReference, GenericList]
        public List<Task> Tasks = new List<Task>();

        [SerializeReference, GenericList]
        public List<Quest> Prerequisites; // List of prerequisite quests
    }
}