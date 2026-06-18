using Dk_Utils.Attributes;
using Dk_Utils.Events;
using System;
using Unity.VisualScripting.YamlDotNet.Core.Tokens;
using UnityEngine;

namespace Dk_Utils.Quests
{
    [System.Serializable]
    public abstract class Task
    {
        [System.Serializable]
        public class TaskData {
            public string id;
            public Status status;
            public float progress;

            public TaskData() {}

            public TaskData(Task task) {
                id = task.id;
                status = task.Status;
                progress = task.Progress;
            }
        }

        public string id;
        public string name;
        public string description;
        public Sprite icon;

        public Status Status { get; protected set; } = Status.NotStarted;

        public bool unTrackOnCompletion { get; set; } = true;
        public event Action<bool> onComplete = null;

        public Action<Task> onQuestProgressChanged;

        [SerializeField, ReadOnly] private float progress;
        public float Progress {
            get => progress;
            protected set {
                float clampedValue = Mathf.Clamp(value, 0f, 100f);
                progress = clampedValue;

                onQuestProgressChanged?.Invoke(this);
                PublishQuestUpdate();
            }
        }

        private EventChannel questUpdateChannel;
        private EventPublishParameters eventPublishParameters;

        protected QuestTrackInfo trackInfo;

        public abstract void Start(QuestTrackInfo questTrackInfo);
        
        public abstract void Track(QuestTrackInfo questTrackInfo);
        //{
        //    if (id != null) this.id = id;
        //    if (questID != null) this.questId = questID;

        //    if (!IsValid()) {
        //        return ;
        //    }


        //    //if (questTrackParameters != null && questTrackChannel) {
        //    //    questTrackChannel.RemoveListener(questTrackParameters);
        //    //}

        //    //questTrackChannel = GetQuestTrackEventChannel();
        //    //questTrackParameters = GenerateQuestTrackingParameters();

        //    //if (questTrackParameters != null && questTrackChannel) {
        //    //    questTrackChannel.AddListener(questTrackParameters);
        //    //}

        //    PublishQuestUpdate();
        //    return true;
        //}

        protected bool IsValid() {
            if (string.IsNullOrEmpty(trackInfo.questID)) {
                Debug.LogError("Quest ID is not set. Cannot track task progress.");
                return false;
            }

            if (questUpdateChannel == null || eventPublishParameters == null) {
                questUpdateChannel = EventRegistry.GetOrCreateEventChannel(QuestsConfig.QuestChannelName);
                eventPublishParameters = new EventPublishParameters {
                    Sender = this,
                    EventName = "TaskUpdate_" + this.id,
                    EventData = this,
                    EventType = GetType(),
                };
            }

            if (questUpdateChannel == null) {
                Debug.LogError("Quest update channel is not initialized. Cannot publish quest update.");
            }

            return true;
        }

        protected abstract void UpdateProgress();

        protected virtual void Success() {
            Status = Status.Success;
            onComplete?.Invoke(true);

            PublishQuestUpdate();

            if (unTrackOnCompletion) {
                Untrack();
                onComplete = null;
            }
        }

        protected virtual void Fail() {
            Status = Status.Failed;
            onComplete?.Invoke(false);

            PublishQuestUpdate();
            
            if (unTrackOnCompletion) {
                Untrack();
                onComplete = null;
            }
        }

        protected virtual void PublishQuestUpdate() {
            questUpdateChannel?.Publish(eventPublishParameters);
        }


        public abstract void Untrack();
        //{
        //    //if (questTrackChannel == null || questTrackParameters == null) return;
        //    //questTrackChannel.RemoveListener(questTrackParameters);
        //    //questUpdateChannel = null;
        //}

        public virtual bool IsCompleted() => Status == Status.Success;

        public virtual void Reset() {
            progress = 0;
            onComplete = null;
            Status = Status.NotStarted;
        }

        public abstract Task Clone();


        public virtual TaskData Capture() {
            return new TaskData(this);
        }

        public virtual void Load(TaskData taskData, bool track = true) {
            if(id != taskData.id) {
                return;
            }

            Status = taskData.status;
            progress = taskData.progress;


            if(track && 
                (Status == Status.Waiting || 
                (!unTrackOnCompletion && IsCompleted()))) {
                Track(trackInfo);
            }
        }

        protected void SetProgressWithOutNotify(float progress) {
            float clampedValue = Mathf.Clamp(progress, 0f, 100f);
            progress = clampedValue;
        }
    }
}