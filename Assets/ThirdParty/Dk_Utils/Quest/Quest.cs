using UnityEngine;
using Dk_Utils.Events;
using System.Collections.Generic;
using System;
using Dk_Utils.EditorTools;
using Dk_Utils.EditorTool;

namespace Dk_Utils.Quests {

    [Serializable]
    public class Quest {
        [SerializeField] private bool useReference = false;

        [ShowIf(nameof(useReference))]
        [SerializeField] private QuestSO questSO;

        [ShowIf(nameof(useReference), false)]
        [field: SerializeField] private QuestInfo questInfo;      

        public QuestInfo info {
            get => useReference ? questSO.info : questInfo;
        }

        public Status Status { get; protected set; } = Status.NotStarted;

        public virtual float Progress { get; set; }

        public Action<Status> OnComplete;


        private bool isInitialized = false;

        public void UpdateStatus() {
            Status = Status.Success;
            foreach (var task in  info.Tasks) {
                if(task.Status == Status.Success) {
                    continue;
                }

                if(Status == Status.Waiting) {
                    Status = Status.Waiting;
                    break;
                }

                if (task.Status == Status.Failed || task.IsCompleted()) {
                    Status= Status.Failed;
                    break;
                }
            }

            switch (Status) {
                case Status.Success:
                    CompleteQuest(true);
                    break;
                case Status.Failed:
                    CompleteQuest(false);
                    break;
                default:
                    PublishQuestUpdate();
                    break;
            }
        }

        public bool IsCompleted() {

            return Status == Status.Success || Status == Status.Failed;
        }

        private EventChannel questUpdateChannel;
        private EventPublishParameters eventPublishParameters;

        private QuestTrackInfo trackInfo;

        private void GeneratePublishParameters() {
            eventPublishParameters = new EventPublishParameters {
                Sender = this,
                EventName = info.QuestID,
                EventData = this,
                EventType = typeof(Quest)
            };
        }

        public virtual void StartQuest(GameObject target = null) {
            if (IsCompleted()) return; // Cannot start a completed quest

            if (!isInitialized) {
                InitializeQuest();
            }

            trackInfo = new QuestTrackInfo {
                questID = info.QuestID,
                target = target,
            };

            Status = Status.Waiting;

            TrackTasks();
            PublishQuestUpdate();
        }

        public void EndQuest() {
            UntrackTasks();
        }

        protected void OnTaskUpdate(Task task) {
            UpdateProgress();
        }

        protected void OnTaskComplete(bool isSuccess) {
            if(!isSuccess) {
                Status = Status.Failed;
                CompleteQuest(false);
            }
            else {
                UpdateStatus();
            }
        }

        protected void UpdateProgress() {
            if (Progress > 100) return; // No need to update if already completed

            float newProgress = Mathf.Clamp(info.Tasks.Count > 0 ? info.Tasks.FindAll(t => t.IsCompleted()).Count / (float)info.Tasks.Count * 100 : 0, 0, 100);
            if (Progress != newProgress) {
                Progress = newProgress;

                UpdateStatus();
            }
        }

        protected virtual void TrackTasks() {
            foreach (var task in info.Tasks) {
                task.onQuestProgressChanged += OnTaskUpdate;
                task.onComplete += OnTaskComplete;

                task.Track(trackInfo);
            }
        }

        protected virtual void UntrackTasks(bool reset = false) {
            foreach (var task in info.Tasks) {
                task.onQuestProgressChanged -= OnTaskUpdate;
                task.onComplete -= OnTaskComplete;

                task.Untrack();
                if (reset) {
                    task.Reset();
                }
            }
        }

        protected virtual void CompleteQuest(bool isSuccess) {
            Status = isSuccess ? Status.Success : Status.Failed;
            UntrackTasks();

            OnComplete?.Invoke(Status);
            PublishQuestUpdate();
        }

        public virtual void ResetQuest() {
            Progress = 0;
            if (Status != Status.NotStarted) {
                UntrackTasks(true);
            }

            trackInfo = null;
            OnComplete = null;
            Status = Status.NotStarted;
        }

        public void InitializeQuest() {
            if (isInitialized) {
                return;
            }

            GeneratePublishParameters();
            questUpdateChannel = EventRegistry.GetOrCreateEventChannel(QuestsConfig.QuestChannelName);

            if (questUpdateChannel == null) {
                Debug.Log(info.QuestName + ": initialization failed");
                return;
            }

            isInitialized = true;
        }

        protected virtual void PublishQuestUpdate() {
            questUpdateChannel?.Publish(eventPublishParameters);
        }

        public virtual bool CheckPrerequisites(Quest prerequisite) {
            // Implement logic to check if this quest can be started based on prerequisites
            // For example, check if prerequisite is completed or not
            return prerequisite.Status == Status.Success;
        }
    }
}