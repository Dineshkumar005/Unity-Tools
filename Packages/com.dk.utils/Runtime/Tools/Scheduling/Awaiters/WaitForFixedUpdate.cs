namespace Dk_Utils.Tools.Scheduling {
    public partial class Scheduler {
        public class WaitForFixedUpdate : Awaiter {
            internal override bool Start() {
                phase = UpdateMode.FixedUpdate;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }
    }
}
