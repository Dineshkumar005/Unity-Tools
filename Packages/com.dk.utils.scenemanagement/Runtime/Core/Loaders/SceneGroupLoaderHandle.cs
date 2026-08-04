using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.SceneManagement {
    public class SceneGroupLoaderHandle {
        public SceneManagementConfig config { get; private set; }
        public SceneGroup sceneGroup { get; private set; }
        public List<Scene> loadingScenes { get; set; } = new List<Scene>();
        public TransitionScene transitionScene { get; private set; }

        public Task<bool> task { get; private set; }
        public bool reload { get; private set; }

        public float TotalProgress {
            get {
                if (loadingScenes.Count == 0) return 1f;

                float sum = 0f;
                for (int i = 0; i < loadingScenes.Count; i++) {
                    var o = loadingScenes[i];

                    float progressValue = 0f;
                    if (o.loadOperation != null) {
                        progressValue = o.loadOperation.progress;
                    }
                    else {
                        progressValue = o.IsActive() ? 1f : 0f;
                    }

                    sum += progressValue;
                }
                return sum / loadingScenes.Count;
            }
        }

        public bool AllDone {
            get {
                for (int i = 0; i < loadingScenes.Count; i++) {
                    if (!loadingScenes[i].IsActive()) return false;
                }
                return true;
            }
        }

        public bool AnyFailed {
            get {
                for (int i = 0; i < loadingScenes.Count; i++) {
                    if (loadingScenes[i].loadOperation != null && loadingScenes[i].loadOperation.isFailed) {
                        return true;
                    }
                }
                return false;
            }
        }

        public event Action<bool> onComplete;
        public bool isAborted { get; internal set; } = false;

        internal bool allowDefaultScenes = true;
        internal HashSet<string> sceneNames = null;
 
        public LoadOperationState State {
            get {
                if (AnyFailed) return LoadOperationState.Failed;
                if (AllDone) return LoadOperationState.Loaded;

                for (int i = 0; i < loadingScenes.Count; i++) {
                    var s = loadingScenes[i];
                    if (s.state != SceneState.Loaded && s.state != SceneState.Active) {
                        return LoadOperationState.Loading;
                    }
                }

                return LoadOperationState.WaitingForActivation;
            }
        }


        public bool AddSceneToLoad(Scene scene) {

            if (scene == null || !scene.IsValid()) {
                Debug.LogWarning($"Scene is null or invalid");
                return false;
            }

            if (loadingScenes.Contains(scene)) {
                Debug.LogWarning($"Scene '{scene.name}' is already in the loading queue");
                return false;
            }

            loadingScenes.Add(scene);
            scene.LoadAsync(false);
            return true;
        }

        public void ActivateAll() {
            if (AnyFailed)
                return;

            foreach (var scene in loadingScenes) {
                if (scene.loadOperation != null)
                    scene.loadOperation.allowSceneActivation = true;
            }
        }

        public SceneGroupLoaderHandle(SceneManagementConfig config, SceneGroup target, bool reload = false, Action<bool> onComplete = null) : 
            this(config, target, true, new string[0], reload, onComplete) { }

        public SceneGroupLoaderHandle(SceneManagementConfig config, SceneGroup target, bool allowDefaultScenes, string[] sceneNames, bool reload = false, Action<bool> onComplete = null) {
            this.config = config;
            this.sceneGroup = target;
            this.onComplete = onComplete;
            this.reload = reload;
            this.allowDefaultScenes = allowDefaultScenes;
            this.sceneNames = sceneNames == null ? null :
                new HashSet<string>(sceneNames);

            Initialize();
        }


        private void Initialize() {
            SetTransitionScene();
            task = reload ? SceneGroupLoader.ReloadSceneGroupAsync(this) : SceneGroupLoader.LoadSceneGroupAsync(this);
        }

        private void SetTransitionScene() {
            transitionScene = null;

            if (sceneGroup.transitionScene.IsValid())
                transitionScene = sceneGroup.transitionScene;

            if (config.defaultTransitionScene.IsValid())
                transitionScene = config.defaultTransitionScene as TransitionScene;
        }

        internal void Complete(bool completed) {
            this.isAborted = true;
            this.onComplete?.Invoke(completed);
        }

    }
}