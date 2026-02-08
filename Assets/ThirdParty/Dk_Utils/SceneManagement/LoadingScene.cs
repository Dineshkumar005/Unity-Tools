using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement
{
    [System.Serializable]
    public class LoadingScene : BaseScene
    {

        public float minLoadDuration;
        public bool autoActivate = true;

        internal bool preLoadingComplete => autoActivate || readyToActivate;
        public bool postLoadingCompleted { get; set; }
        public bool readyToActivate { get; set; }

        public bool minLoadDurationElapsed => startTime >= 0 && Time.realtimeSinceStartup - startTime > minLoadDuration;

        private float startTime = -1;


        internal SceneLoadHandle PostLoad(Action<bool> onComplete = null) {
            postLoadingCompleted = false;
            BeginUnload();
            return SceneLoader.Load(this, true, true, onComplete);
        }

        internal override SceneLoadHandle LoadAsync(bool allowSceneActivation = true, Action<bool> onComplete = null)
        {
            startTime = Time.realtimeSinceStartup;
            readyToActivate = false;
            return SceneLoader.Load(this, true, false, onComplete);
        }

        public override void UnloadAsync()
        {
            base.UnloadAsync();

            if(state == SceneState.NotLoaded) {
                startTime = -1;
            }
        }
    }
}