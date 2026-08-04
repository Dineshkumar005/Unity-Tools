namespace Dk_Utils.Tools.Scheduling {
    public partial class Scheduler {
        public class WaitForEndOfFrame : Awaiter {
            internal override bool Start() {
                phase = UpdateMode.EndOfFrame;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }

    }

}
