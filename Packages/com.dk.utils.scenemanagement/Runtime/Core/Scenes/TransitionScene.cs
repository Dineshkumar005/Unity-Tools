using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.SceneManagement {
    [System.Serializable]
    public class TransitionScene : BaseScene {

        public float minLoadDuration;
        public bool autoActivate = true;
        public Action<Task> postLoadOpertaions;

        internal bool preLoadingComplete => autoActivate || readyToActivate;
        public bool postLoadingCompleted { get; set; }
        public bool readyToActivate { get; set; }

        public bool minLoadDurationElapsed => startTime >= 0 && Time.realtimeSinceStartup - startTime > minLoadDuration;

        private float startTime = -1;



        internal SceneLoadHandle PostLoad(Action<bool> onComplete = null) {
            postLoadingCompleted = false;
            return SceneLoader.LoadSceneAsync(this, true, true, onComplete);
        }

        public override SceneLoadHandle LoadAsync(bool allowSceneActivation = true, Action<bool> onComplete = null) {
            startTime = Time.realtimeSinceStartup;
            readyToActivate = false;
            return SceneLoader.LoadSceneAsync(this, true, false, onComplete);
        }

        public override void UnloadAsync() {
            base.UnloadAsync();

            if (state == SceneState.UnLoaded) {
                startTime = -1;
            }
        }
    }
}