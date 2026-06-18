using Dk_Utils.Attributes;
using System.Collections.Generic;
using UnityEngine;
using static Dk_Utils.Quests.TaskGroup;

namespace Dk_Utils.Quests {

    [System.Serializable ]
    public class TaskQueue : Task {

        [System.Serializable]
        public class TaskQueueData : TaskData {
            public int currentIndex;
            public List<TaskData> taskDataList = new();

            public TaskQueueData(TaskQueue taskQueue) : base(taskQueue) {
                currentIndex = taskQueue.currentIndex;
                foreach (var task in taskQueue.queue) {
                    taskDataList.Add(task.Capture());
                }
            }
        }



        [SerializeReference, GenericList]
        public List<Task> queue = new List<Task>();
        private int currentIndex = 0;

        public override Task Clone() {
            TaskQueue clone = new TaskQueue() {
                id = id,
                name = name,
                description = description,
                icon = icon,
                unTrackOnCompletion = unTrackOnCompletion,
            };
            
            clone.queue = new();
            foreach (var item in queue) {
                clone.queue.Add(item.Clone());
            }

            return clone;
        }


        public override void Start(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;
            currentIndex = 0;

            if (currentIndex >= queue.Count) {
                Success();
                return;
            }

            StartTask();
        }

        public override void Track(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            TrackTask();
        }

        private void StartTask() {
            var task = queue[currentIndex];
            task.Start(trackInfo);
            TrackTask();
        }

        private void TrackTask() {
            var task = queue[currentIndex];
            task.onComplete += OnTaskComplete;
        }

        private void OnTaskComplete(bool isSuccess) {
            UntrackTask();

            if (isSuccess) {
                currentIndex++;
                StartTask();
            }
            else {
                Fail();
            }
        }

        private void UntrackTask() {
            if (currentIndex >= queue.Count) {
                return;
            }

            var task = queue[currentIndex];
            task.onComplete -= OnTaskComplete;
            task.Untrack();
        }



        public override void Untrack() {
            UntrackTask();
        }

        protected override void UpdateProgress() {
            Progress = 100f * currentIndex / (queue.Count - 1f);
        }


        public override void Reset() {
            base.Reset();
            foreach (var task in queue) {
                task.Reset();
            }
        }

        public override TaskData Capture() {
            return new TaskQueueData(this);
        }

        public override void Load(TaskData taskData, bool track = true) {
            if (taskData.id != id) {
                return;
            }

            Status = taskData.status;
            SetProgressWithOutNotify(taskData.progress);

            if (taskData is not TaskQueueData queueData) {
                return;
            }

            currentIndex = queueData.currentIndex;

            foreach (var task in queue) {
                foreach (var data in queueData.taskDataList) {
                    if (task.id == data.id) {
                        task.Load(data, false);
                    }
                }
            }

            if (track &&
                (Status == Status.Waiting ||
                (!unTrackOnCompletion && IsCompleted()))) {
                Track(trackInfo);
            }
        }
    }
}
