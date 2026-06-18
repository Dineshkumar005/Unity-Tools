using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.Attributes;

namespace Dk_Utils.Quests 
{
    [System.Serializable]
    public class QuestInfo {
        public string QuestName;
        public string QuestID; // Unique identifier for the quest
        [TextArea] public string Description;
        [TextArea] public string Objective;

        public Sprite Icon;
        public List<string> Tags = new List<string>();

        [SerializeReference, GenericList]
        public List<Task> Tasks = new List<Task>();

        public bool removeOnComplete;
        public bool unTrackOnComplete;

        public List<string> Prerequisites; // List of prerequisite quests


        public virtual QuestInfo Clone() {
            var clone = new QuestInfo();
            clone.QuestName = QuestName;
            clone.Description = Description;
            clone.Objective = Objective;
            clone.Icon = Icon;
            clone.QuestID = QuestID;
            clone.removeOnComplete = removeOnComplete;
            clone.unTrackOnComplete = unTrackOnComplete;
            clone.Tags = new List<string>();
            clone.Tasks = new List<Task>();
            clone.Prerequisites = new List<string>();

            foreach (string tag in Tags) {
                clone.Tags.Add(tag);
            }

            foreach (var task in Tasks) {
                clone.Tasks.Add(task.Clone());
            }

            foreach (var questID in Prerequisites) {
                clone.Prerequisites.Add(questID);
            }

            return clone;
        }
    }
}