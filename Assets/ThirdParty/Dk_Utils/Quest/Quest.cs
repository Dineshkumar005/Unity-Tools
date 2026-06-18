using Dk_Utils.Attributes;
using Dk_Utils.Events;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace Dk_Utils.Quests {

    [Serializable]
    public class Quest {

        [Serializable]
        public class QuestData {
            public string questID;
            public Status status;
            public float progress;

            public List<Task.TaskData> taskDataList = new();

            public QuestData() { }

            public QuestData(Quest quest) {
                questID = quest.info.QuestID;
                status = quest.Status;
                progress = quest.Progress;

                foreach (var task in quest.info.Tasks) {
                    taskDataList.Add(task.Capture());
                }
            }
        }

        [SerializeField] private bool useReference = false;

        [ShowIf(nameof(useReference)), JsonIgnore]
        [SerializeField] private QuestSO questSO;

        [ShowIf(nameof(useReference), false)]
        [field: SerializeField] private QuestInfo questInfo;      

        public QuestInfo info {
            get {
                if (useReference) {
                    questInfo = questSO.info;
                }
                return questInfo;
            }
        }

        public Status Status { get; protected set; } = Status.NotStarted;
        public virtual float Progress { get; set; }


        public event Action<Status> OnComplete;
        private bool isInitialized = false;


        public Quest() {}

        public Quest(QuestInfo info) {
            questInfo = info;
            InitializeQuest();
        }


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
        private EventPublishParameters questUpdateParameters;
        private readonly static HashSet<string> questUpdateTags = new HashSet<string>() { QuestsConfig.questUpdateTag };

        private QuestTrackInfo trackInfo;

        private void GeneratePublishParameters() {
            questUpdateParameters = new EventPublishParameters {
                Sender = this,
                EventName = info.QuestID,
                EventData = this,
                EventType = typeof(Quest),
                Tags = questUpdateTags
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

            StartTasks();
            PublishQuestUpdate();
        }

        public virtual void Tack(GameObject target = null) {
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

        protected virtual void StartTasks() {
            foreach (var task in info.Tasks) {
                task.onQuestProgressChanged += OnTaskUpdate;
                task.onComplete += OnTaskComplete;

                task.Start(trackInfo);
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
            if (!questInfo.removeOnComplete) {
                if (!questInfo.unTrackOnComplete) {
                    return;
                }
            }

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

            // clone
            questInfo = questSO ? questSO.info.Clone() : questInfo.Clone();


            GeneratePublishParameters();
            questUpdateChannel = EventRegistry.GetOrCreateEventChannel(QuestsConfig.QuestChannelName);

            if (questUpdateChannel == null) {
                Debug.Log(info.QuestName + ": initialization failed");
                return;
            }

            isInitialized = true;
        }

        protected virtual void PublishQuestUpdate() {
            questUpdateChannel.Publish(questUpdateParameters);
        }

        public virtual bool CheckPrerequisites(Quest prerequisite) {
            // Implement logic to check if this quest can be started based on prerequisites
            // For example, check if prerequisite is completed or not
            return prerequisite.Status == Status.Success;
        }

        public virtual Quest Clone() {
            Quest clone = new Quest();
            clone.questInfo = questInfo.Clone();
            clone.InitializeQuest();

            return clone;
        }

        // quest Data
        //....

        
        public virtual QuestData Capture() {
            return new QuestData(this);
        }

        public virtual void Load(QuestData data) {
            if(data.questID != info.QuestID) {
                return;
            }

            Status = data.status;
            Progress = data.progress;

            bool track = !info.removeOnComplete && !info.unTrackOnComplete;
            foreach (var task in info.Tasks) {
                foreach (var taskData in data.taskDataList) {
                    if (task.id == taskData.id) {
                        task.Load(taskData, track);
                    }
                }
            }
        }
    }
}