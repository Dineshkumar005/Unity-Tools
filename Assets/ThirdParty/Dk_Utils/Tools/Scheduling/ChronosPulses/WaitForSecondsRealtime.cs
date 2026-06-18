using UnityEngine;

namespace Dk_Utils.Tools.Scheduling {
    public partial class Chronos {
        public class WaitForSecondsRealtime : ChronosPulse {
            public float duration = 0;
            public bool pauseOnZeroTimeScale = false;
            internal float timeElapsed = 0;

            public float remainingDuration => duration - timeElapsed;

            public WaitForSecondsRealtime(float seconds, bool pauseOnZeroTimeScale = false) {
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

                if (!pauseOnZeroTimeScale || !Mathf.Approximately(Time.timeScale, 0f)) {
                    timeElapsed += Time.unscaledDeltaTime;
                }

                if (timeElapsed >= duration) {
                    isValid = false;
                }

                return true;
            }

            public override void Reset() {
                timeElapsed = 0;
                isValid = true;
            }

            public WaitForSecondsRealtime With(float duration) {
                this.duration = duration;
                timeElapsed = 0;
                isValid = true;
                return this;
            }
        }
    }
}
