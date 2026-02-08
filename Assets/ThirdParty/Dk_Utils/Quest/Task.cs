using Dk_Utils.EditorTools;
using Dk_Utils.Events;
using System;
using UnityEngine;

namespace Dk_Utils.Quests
{
    [System.Serializable]
    public abstract class Task
    {
        public string id;
        public string name;
        public string description;
        public Sprite icon;

        public Status Status { get; protected set; } = Status.NotStarted;

        public bool unTrackOnCompletion { get; set; } = true;
        public Action<bool> onComplete = null;

        public Action<Task> onQuestProgressChanged;

        [SerializeField, ReadOnly] private float progress;
        public float Progress {
            get => progress;
            protected set {
                float clampedValue = Mathf.Clamp(value, 0f, 100f);
                progress = clampedValue;

                onQuestProgressChanged?.Invoke(this);
                PublishQuestUpdate();

                if (IsCompleted() && unTrackOnCompletion) {
                    Untrack(); // Automatically untrack the task when completed
                }
            }
        }

        private EventChannel questUpdateChannel;
        private EventPublishParameters eventPublishParameters;

        protected QuestTrackInfo trackInfo;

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

            if (unTrackOnCompletion) {
                Untrack();
                onComplete = null;
            }
        }

        protected virtual void Fail() {
            Status = Status.Failed;
            onComplete?.Invoke(false);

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

        public virtual bool IsCompleted() => Progress >= 100f;

        public virtual void Reset() {
            progress = 0;
            onComplete = null;
            Status = Status.NotStarted;
        }
    }
}