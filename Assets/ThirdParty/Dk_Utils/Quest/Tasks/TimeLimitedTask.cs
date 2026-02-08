using Dk_Utils.Tools;
using System;
using UnityEngine;

namespace Dk_Utils.Quests {
    [System.Serializable]
    public class TimeLimitedTask : Task {
        [Min(0)]
        public float Duration;
        public bool pauseOnTimeScaleZero = false;

        protected bool isFailed = false;
        private Timing.CoroutineHandle coroutine;

        public override void Track(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            if (!IsValid()) {
                Fail();
                return;
            }

            coroutine = Timing.StartWaitForSeconds(Duration, OnRoutineComplete, pauseOnTimeScaleZero);
            Status = Status.Success;

            UpdateProgress();
            return;
        }

        private void OnRoutineComplete() {
            isFailed = true;
            coroutine = null;
            Fail();
        }

        public override void Untrack() {
            StopCoroutine();
        }

        private void StopCoroutine() {
            if (coroutine != null) {
                Timing.StopManaged(coroutine);
            }
            coroutine = null;
        }

        protected override void UpdateProgress() {
            Progress = isFailed ? 0 : 100f;
        }

        public override bool IsCompleted() {
            return isFailed;
        }

        public override void Reset() {
            StopCoroutine();
            isFailed = false;
        }
    }
}