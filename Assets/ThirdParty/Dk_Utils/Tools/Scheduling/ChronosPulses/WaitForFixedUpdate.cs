namespace Dk_Utils.Tools.Scheduling {


    public partial class Chronos {
        public class WaitForFixedUpdate : ChronosPulse {
            internal override bool Start() {
                phase = ChronosPhase.FixedUpdate;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }
    }
}
