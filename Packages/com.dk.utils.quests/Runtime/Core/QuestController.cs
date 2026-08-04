using Dk_Utils.Events;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Quests {
    [Serializable]
    public partial class QuestController : MonoBehaviour {
        public Action<Quest> OnQuestCompleted;
        public int activeQuestLimit = 5;

        [NonSerialized] public Dictionary<string, Quest> activeQuests = new();
        [NonSerialized] public Dictionary<string, Quest> completedQuests = new();


        public string questChannelName = "Quests";

        private EventChannel questUpdateChannel;
        public Action<Quest> OnQuestUpdateEvent;

        private EventListenerParameters questTrackParameters;

        private ObjectID objectID;

        private void Awake() {
            objectID = GetComponent<ObjectID>();
        }

        private void Start() {
            GenerateQuestTrackParameters();

            questUpdateChannel = EventRegistry.GetOrCreateEventChannel(questChannelName);
            questUpdateChannel.AddListener(questTrackParameters);
        }

        public void GenerateQuestTrackParameters() {
            questTrackParameters = new EventListenerParameters {
                Sender = this,
                EventType = typeof(Quest),
                Callback = (data) => {
                    if (!data.IsEmpty()) {
                        if (data.EventData is Quest quest) {

                            if (data.HasTags(QuestsConfig.startQuestTag)) {
                                AddQuest(quest);
                            }
                            else if (data.HasTags(QuestsConfig.endQuestTag)) {
                                RemoveQuest(quest.info.QuestID);
                            }
                            else if (data.HasTags(QuestsConfig.questUpdateTag)) {
                                OnQuestUpdate(quest.info.QuestID);
                            }

                        }
                        else {
                            Debug.LogWarning("Received EventData is not of type Quest.");
                        }
                    }
                    else {
                        Debug.LogWarning("Received data is not of type EventServiceCallbackContext or eventData is null.");
                    }
                },
                DataFilter = (data) => {
                    return data is Quest;
                }
            };
        }

        private void OnQuestUpdate(string questID) {
            if (!activeQuests.TryGetValue(questID, out var quest)) {
                return;
            }

            if (quest.IsCompleted()) {
                OnQuestUpdateEvent?.Invoke(quest);

                if (!quest.info.removeOnComplete && !completedQuests.ContainsKey(questID)) {
                    completedQuests[questID] = quest;
                }

                OnQuestCompleted?.Invoke(quest);
                activeQuests.Remove(questID);

                return;
            }
            else if (!activeQuests.ContainsKey(questID)) {
                return;
            }

            OnQuestUpdateEvent?.Invoke(quest);
        }

        public void AddQuest(Quest quest) {
            if (quest == null) return;

            if (completedQuests.ContainsKey(quest.info.QuestID)) {
                return;
            }


            if (!activeQuests.ContainsKey(quest.info.QuestID)) {
                if (activeQuestLimit == -1 || activeQuests.Count < activeQuestLimit) {
                    activeQuests[quest.info.QuestID] = quest;
                    quest.StartQuest(gameObject);
                }
                else {
                    Debug.LogWarning("Active quest limit reached. Cannot add more quests.");
                }
            }
            else {
                Debug.LogWarning("Quest is already active.");
            }
        }

        public bool RemoveQuest(string questID) {
            if (activeQuests.Remove(questID)) {
                return true;
            }

            if (completedQuests.Remove(questID)) {
                return true;
            }

            return false;
        }

        private void OnDestroy() {
            if (questUpdateChannel != null) {
                questUpdateChannel.RemoveListener(questTrackParameters);
            }
        }
    }
}