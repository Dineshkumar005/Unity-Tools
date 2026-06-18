using System;

namespace Dk_Utils.Tools.Scheduling {
    public partial class Chronos {
        public class WaitWhile : ChronosPulse {
            public Func<bool> predicate;

            public WaitWhile(Func<bool> predicate) {
                this.predicate = predicate;
            }

            internal override bool Tick() {
                isValid = predicate?.Invoke() ?? false;
                return isValid;
            }
        }
    }
}
