namespace Dk_Utils.Tools.Scheduling {
    public partial class Chronos {
        public class WaitFor : ChronosPulse {
            public ChronosLeyLink layLink;

            public WaitFor(ChronosLeyLink layLink) {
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
