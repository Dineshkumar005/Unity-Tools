using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Quests {
    [System.Serializable]
    public class TimeLimitedTask : Task {

        [System.Serializable]
        public class TimeLimitedTaskData : TaskData {
            public float remainingDuration;

            public TimeLimitedTaskData(TimeLimitedTask timeLimitedTask) : base(timeLimitedTask) {
                remainingDuration = timeLimitedTask.wait.remainingDuartion;
            }
        }

        [Min(0)]
        public float duration;
        public bool successOnCompletion;

        protected bool exceededTimeLimit = false;

        private Chronos.WaitForSeconds wait = new Chronos.WaitForSeconds(0);
        private ChronosLeyLink coroutine;

        public override void Start(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;
            
            if (!IsValid()) {
                Fail();
                return;
            }
            wait.With(duration);
            Track(trackInfo);
        }

        public override void Track(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            coroutine = Chronos.Start(TrackRoutine());
            Status = successOnCompletion ? Status.Waiting : Status.Success;

            UpdateProgress();
            return;
        }

        private IEnumerator<ChronosPulse> TrackRoutine() {
            yield return wait;

            exceededTimeLimit = true;
            coroutine = null;

            if (successOnCompletion) {
                UpdateProgress();
                Success();
            }
            else {
                UpdateProgress();
                Fail();
            }
        }

        public override void Untrack() {
            StopCoroutine();
        }

        private void StopCoroutine() {
            if (coroutine != null) {
                Chronos.StopManaged(coroutine);
            }
            coroutine = null;
        }

        protected override void UpdateProgress() {
            Progress = IsCompleted() ? 100 : 0;
        }

        public override bool IsCompleted() {
            if (successOnCompletion) {
                return exceededTimeLimit;
            }

            return !exceededTimeLimit;
        }

        public override void Reset() {
            StopCoroutine();
            exceededTimeLimit = false;
        }

        public override Task Clone() {
            return new TimeLimitedTask() {
                id = id,
                name = name,
                description = description,
                icon = icon,
                unTrackOnCompletion = unTrackOnCompletion,

                duration = duration,
                successOnCompletion = successOnCompletion
            };
        }


        public override TaskData Capture() {
            return new TimeLimitedTaskData(this);
        }

        public override void Load(TaskData taskData, bool track = true) {
            if (id != taskData.id) {
                return;
            }

            Status = taskData.status;
            SetProgressWithOutNotify(taskData.progress);

            if(taskData is TimeLimitedTaskData data) {
                wait.With(duration - data.remainingDuration);
            }

            if (track && (Status == Status.Waiting || !unTrackOnCompletion)) {
                Track(trackInfo);
            }
        }
    }
}