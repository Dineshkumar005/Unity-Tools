using System;

namespace Dk_Utils.Tools.Scheduling {

    /// <summary>
    /// The Heartbeat of Chronos
    /// </summary>
    public class ChronosPulse {

        public Action onComplete;
        internal ChronosPhase phase = ChronosPhase.Update;

        public bool isValid { get; protected set; } = true;

        internal virtual bool Start() {
            return isValid;
        }

        internal virtual bool Tick() {
            return isValid;
        }

        public virtual void Reset() {

        }
    }
}
