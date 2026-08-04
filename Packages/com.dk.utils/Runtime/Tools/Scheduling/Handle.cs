namespace Dk_Utils.Tools.Scheduling {
    public class Handle {
        internal Awaitable flow;

        public int id {
            get {
                return flow == null ? -1 : flow.id;
            }
        }

        public bool isPaused {
            get {
                return flow != null && flow.isPaused;
            }
        }

        public bool isRunning {
            get {
                return flow != null && flow.isRunning;
            }
        }


        internal Handle(Awaitable flow) {
            this.flow = flow;
        }

        public void Pause() {
            flow?.Pause();
        }

        public void Continue() {
            flow?.Continue();
        }

        public void Stop() {
            if (flow != null) {
                flow.isRunning = false;
            }
        }
    }
}