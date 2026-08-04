#if HAS_SAVE_SYSTEM

using Dk_Utils.Saves;
using System.Collections.Generic;

namespace Dk_Utils.Quests
{
    public partial class QuestController : ISaveable
    {
        public string UniqueID => objectID.ObjectName;

        public object CaptureState()
        {
            List<Quest.QuestData> data = new List<Quest.QuestData>();
            foreach (var quest in activeQuests)
            {
                data.Add(quest.Value.Capture());
            }

            foreach (var quest in completedQuests)
            {
                data.Add(quest.Value.Capture());
            }

            return data;
        }

        public void RestoreState(object state)
        {
            if (state is List<Quest.QuestData> questDataList)
            {
                foreach (var questData in questDataList)
                {
                    if (activeQuests.TryGetValue(questData.questID, out var quest))
                    {
                        quest.Load(questData);
                    }

                    if (completedQuests.TryGetValue(questData.questID, out quest))
                    {
                        quest.Load(questData);
                    }
                }
            }
        }
    }
}

#endif