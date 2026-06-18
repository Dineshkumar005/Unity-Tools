namespace Dk_Utils.Tools {

    [System.Serializable]
    public class Timer {
        public float interval = 0.1f;
        private float timeElapsed;

        public Timer() { }
        public Timer(float interval) {
            this.interval = interval;

        }

        public bool Update(float time) {
            this.timeElapsed += time;
            if (this.timeElapsed > interval) {
                this.timeElapsed = 0;
                return true;
            }
            return false;
        }


        public void Reset() {
            this.timeElapsed = 0;
        }
    }
}
