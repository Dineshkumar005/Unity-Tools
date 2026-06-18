using System;
using UnityEngine;

namespace Dk_Utils.Tools.Scheduling {
    public partial class Chronos {
        public class WaitUntil : ChronosPulse {
            public Func<bool> predicate;
            public float timeout;
            public WaitTimeoutMode timeoutMode;
            public Action onTimeOut;

            private float timeElapsed;

            public WaitUntil(Func<bool> predicate) {
                this.predicate = predicate;
            }

            public WaitUntil(Func<bool> predicate, float timeout, Action onTimeout, WaitTimeoutMode timeoutMode = WaitTimeoutMode.Realtime) {
                this.predicate = predicate;
                this.timeout = timeout;
                this.timeoutMode = timeoutMode;
            }

            internal override bool Start() {
                isValid = predicate != null && !predicate.Invoke();
                return isValid;
            }

            internal override bool Tick() {
                if (!isValid) {
                    return false;
                }

                if (predicate.Invoke()) {
                    isValid = false;
                    return false;
                }

                switch (timeoutMode) {
                    case WaitTimeoutMode.Realtime:
                        timeElapsed += Time.unscaledDeltaTime;
                        break;
                    case WaitTimeoutMode.InGameTime:
                        timeElapsed += Time.deltaTime;
                        break;
                }

                if (timeElapsed >= timeout) {
                    onTimeOut?.Invoke();
                    isValid = false;
                    return false;
                }


                return true;
            }

            public override void Reset() {
                timeElapsed = 0;
            }
        }
    }
}
