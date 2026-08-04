using System;

namespace Dk_Utils.Tools.Scheduling {
    public class Awaiter {
        public Action onComplete;
        internal UpdateMode phase = UpdateMode.Update;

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
