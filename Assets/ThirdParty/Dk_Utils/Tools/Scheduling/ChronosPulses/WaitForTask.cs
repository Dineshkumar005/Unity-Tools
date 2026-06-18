using System.Threading.Tasks;

namespace Dk_Utils.Tools.Scheduling {
    public partial class Chronos {
        public class WaitForTask : ChronosPulse {
            public Task task;

            public WaitForTask(Task task) {
                this.task = task;
            }

            internal override bool Start() {
                isValid = task != null;
                return isValid;
            }

            internal override bool Tick() {
                isValid = task != null && !task.IsCompleted;
                return isValid;
            }
        }
    }
}