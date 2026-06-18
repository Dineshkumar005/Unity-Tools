using Dk_Utils.Events;
using UnityEngine;

namespace Dk_Utils.Quests
{
    public class QuestsConfig
    {
        public static string QuestChannelName = "Quests";

        public const string startQuestTag = "StartQuest";
        public const string endQuestTag = "EndQuest";
        public const string questUpdateTag = "QuestUpdate";

        public static void PublishQuestUpdate(EventPublishParameters parameters)
        {
            var channel = EventRegistry.GetOrCreateEventChannel(QuestChannelName);
            if (channel != null)
            {
                channel.Publish(parameters);
            }
            else
            {
                Debug.LogError($"Failed to publish quest update: Channel '{QuestChannelName}' not found.");
            }
        }
    }
}