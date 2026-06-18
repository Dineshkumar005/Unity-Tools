namespace Dk_Utils.Tools.Scheduling {

    public partial class Chronos {
        public class WaitForEndOfFrame : ChronosPulse {
            internal override bool Start() {
                phase = ChronosPhase.EndOfFrame;
                return true;
            }
            internal override bool Tick() {
                isValid = false;
                return isValid;
            }
        }
        
    }

}
