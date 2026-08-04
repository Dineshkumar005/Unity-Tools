using UnityEngine;

namespace Dk_Utils.Tools.Scheduling {
    public partial class Scheduler {
        public class WaitForSeconds : Awaiter {
            public float duration = 0;
            internal float timeElapsed = 0;

            public float remainingDuration => duration - timeElapsed;

            public WaitForSeconds(float seconds) {
                duration = seconds;
            }

            internal override bool Start() {
                isValid = timeElapsed <= duration && duration > 0;
                return isValid;
            }

            internal override bool Tick() {
                if (!isValid) {
                    return false;
                }

                timeElapsed += Time.deltaTime;
                if (timeElapsed >= duration) {
                    isValid = false;
                }

                return true;
            }

            public override void Reset() {
                timeElapsed = 0;
            }


            public WaitForSeconds With(float duration) {
                this.duration = duration;
                timeElapsed = 0;
                return this;
            }
        }
    }
}
