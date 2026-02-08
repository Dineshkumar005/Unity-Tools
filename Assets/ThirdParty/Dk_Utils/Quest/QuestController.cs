using System.Collections.Generic;
using System;
using UnityEngine;
using Dk_Utils.Events;

namespace Dk_Utils.Quests
{
    public class QuestController : MonoBehaviour
    {
        public Action<Quest> OnQuestCompleted;
        public int activeQuestLimit = 5;

        public List<Quest> initialQuests = new List<Quest>();

        public List<Quest> activeQuests = new List<Quest>();
        public List<Quest> completedQuests = new List<Quest>();


        public string eventChannelName = "QuestUpdateChannel";
        private EventChannel questUpdateChannel;
        public Action<Quest> OnQuestUpdateEvent;


        private void Start() {
            questUpdateChannel = EventRegistry.GetOrCreateEventChannel(eventChannelName);
            questUpdateChannel.AddListener(GetListenerParameters());

            foreach (var quest in initialQuests) {
                if (quest != null) {
                    AddQuest(quest);
                    quest.StartQuest(gameObject);
                }
                else {
                    Debug.LogWarning("Initial quest is null. Skipping.");
                }
            }
        }

        public EventListenerParameters GetListenerParameters() {
            return new EventListenerParameters {
                Sender = this,
                EventType = typeof(Quest),
                Callback = (data) => {
                    if (!data.IsEmpty()) {
                        if (data.EventData is Quest quest) {
                            OnQuestUpdate(quest);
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

        private void OnQuestUpdate(Quest quest) {
            if (quest == null) return;
            if (quest.IsCompleted()) {
                if (!completedQuests.Contains(quest)) {
                    completedQuests.Add(quest);
                    OnQuestCompleted?.Invoke(quest);
                }
                activeQuests.Remove(quest);
            }
            else {
                if (!activeQuests.Contains(quest)) {
                    if (activeQuests.Count < activeQuestLimit) {
                        activeQuests.Add(quest);
                    }
                    else {
                        Debug.LogWarning("Active quest limit reached. Cannot add more quests.");
                    }
                }
            }
            OnQuestUpdateEvent?.Invoke(quest);
        }

        public void AddQuest(Quest quest) {
            if (quest == null) return;
            if (!activeQuests.Contains(quest)) {
                if (activeQuests.Count < activeQuestLimit) {
                    activeQuests.Add(quest);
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

        public void RemoveQuest(Quest quest) {
            if (quest == null) return;

            if (activeQuests.Contains(quest)) {
                activeQuests.Remove(quest);
            }

            if (completedQuests.Contains(quest)) {
                completedQuests.Remove(quest);
            }
        }

        private void OnDestroy() {
            if (questUpdateChannel != null) {
                questUpdateChannel.RemoveListener(GetListenerParameters());
            }
        }
    }
}