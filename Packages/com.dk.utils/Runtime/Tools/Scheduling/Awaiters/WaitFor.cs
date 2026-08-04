namespace Dk_Utils.Tools.Scheduling {
    public partial class Scheduler {
        public class WaitFor : Awaiter {
            public Handle layLink;

            public WaitFor(Handle layLink) {
                this.layLink = layLink;
            }

            internal override bool Start() {
                return layLink != null;
            }

            internal override bool Tick() {
                isValid = layLink != null && layLink.isRunning;
                return isValid;
            }
        }
    }
}
