using Dk_Utils.Attributes;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Quests {

    [System.Serializable]
    public class TaskGroup : Task {

        [System.Serializable]
        public class TaskGroupData : TaskData {
            public List<TaskData> taskDataList = new();
            public int requiredCompletions;

            public TaskGroupData(TaskGroup taskGroup) : base(taskGroup) {
                requiredCompletions = taskGroup.requiredCompletions;
                foreach (var task in taskGroup.tasks) {
                    taskDataList.Add(task.Capture());
                }
            }
        }


        public bool completeAll = true;

        [Min(1), ShowIf(nameof(completeAll), false)]
        public int requiredCompletions = 1;

        [SerializeReference, GenericList]
        public List<Task> tasks = new();


        private int completedTasksCount = 0;
        private int failedTasksCount = 0;


        public override void Start(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            if (!IsValid()) {
                Fail();
                return;
            }

            completedTasksCount = 0;
            failedTasksCount = 0;

            if (completeAll) {
                requiredCompletions = tasks.Count;
            }

            StartTasks();
        }

        protected virtual void StartTasks() {
            foreach (var task in tasks) {
                task.onComplete += OnTaskComplete;

                task.Start(trackInfo);
            }
        }

        protected virtual void TrackTasks() {
            foreach (var task in tasks) {
                task.onComplete += OnTaskComplete;

                task.Track(trackInfo);
            }
        }

        protected virtual void UntrackTasks(bool reset = false) {
            foreach (var task in tasks) {
                task.onComplete -= OnTaskComplete;

                task.Untrack();
                if (reset) {
                    task.Reset();
                }
            }
        }

        protected void OnTaskComplete(bool success) {
            completedTasksCount += success ? 1 : 0;
            failedTasksCount += success ? 0 : 1;

            if (requiredCompletions <= completedTasksCount) {
                Success();
            }
            else if (tasks.Count - requiredCompletions < failedTasksCount) {
                Fail();
            }
            else UpdateProgress();
        }

        public override Task Clone() {
            var clone = new TaskGroup();

            clone.id = id;
            clone.name = name;
            clone.description = description;
            clone.requiredCompletions = requiredCompletions;
            clone.tasks = tasks;

            clone.completeAll = completeAll;
            clone.requiredCompletions = requiredCompletions;
            clone.tasks = new();

            foreach (var task in tasks) {
                clone.tasks.Add(task.Clone());
            }

            return clone;
        }

        public override void Track(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            if (!IsValid()) {
                return;
            }

            TrackTasks();
        }

        protected override void UpdateProgress() {
            Progress = completedTasksCount * 100 / requiredCompletions;
        }

        public override void Untrack() {
            UntrackTasks(true);
        }

        public override void Reset() {
            base.Reset();
            foreach (var task in tasks) {
                task.Reset();
            }
        }


        public override TaskData Capture() {
            return new TaskGroupData(this);
        }

        public override void Load(TaskData taskData, bool track = true) {
            if (taskData.id != id) {
                return;
            }

            Status = taskData.status;
            SetProgressWithOutNotify(taskData.progress);

            if (taskData is not TaskGroupData groupData) {
                return;
            }

            requiredCompletions = groupData.requiredCompletions;

            foreach (var task in tasks) {
                foreach (var data in groupData.taskDataList) {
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
