using System;
using System.Collections.Generic;
using System.Linq;

//using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement
{
    public class SceneGroupLoader
    {
        public SceneGroup sceneGroup { get; private set; }
        private List<Scene> loadingScenes { get; set; } = new List<Scene>();


        private LoadingScene loadingScene => sceneGroup.loadingScene;

        public Task<bool> task { get; private set; }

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

        public bool isAborted { get; private set; } = false;

        public LoadOperationState State
        {
            get
            {
                if (AnyFailed) return LoadOperationState.Failed;
                if (AllDone) return LoadOperationState.Completed;

                for (int i = 0; i < loadingScenes.Count; i++) {
                    var s = loadingScenes[i];
                    if (s.state != SceneState.Loaded && s.state != SceneState.Active) {
                        return LoadOperationState.Loading;
                    }
                }

                return LoadOperationState.WaitingForActivation;
            }
        }

        public Action<bool> onComplete { get; private set; }

        private void AddSceneToLoad(Scene scene)
        {

            if (scene == null || !scene.IsValid())
            {
                Debug.LogWarning($"Scene is null or invalid");
                return;
            }
            
            loadingScenes.Add(scene);
            scene.LoadAsync(false);
        }

        public void ActivateAll()
        {
            if (AnyFailed)
                return;

            foreach (var scene in loadingScenes)
            {
                if (scene.loadOperation != null)
                    scene.loadOperation.allowSceneActivation = true;
            }
        }

        public SceneGroupLoader(SceneGroup target, Action<bool> onComplete = null)
        {
            this.sceneGroup = target;
            this.onComplete = onComplete;

            task = LoadScenes();
        }

        private async Task<bool> LoadScenes()
        {
            bool useLoadingScreen = loadingScene.IsValid();

            if (useLoadingScreen) {
                await loadingScene.LoadAsync();
            }

            foreach (var scene in sceneGroup.scenes)
            {
                if (scene.loadOnStart) {
                    AddSceneToLoad(scene);
                }
            }


            bool requiresPostLoading = false;
            foreach (var scene in loadingScenes) {
                if (scene.requiresPostLoading) {
                    requiresPostLoading = true;
                    break;
                }
            }

            bool preloadCompleted = false;
            SceneLoadHandle postLoadHandle = null;

            while (!AllDone)
            {
                switch (State)
                {
                    case LoadOperationState.Loading:
                        break;

                    case LoadOperationState.WaitingForActivation:
                        if (useLoadingScreen) {
                            if (preloadCompleted) {
                                break;
                            }

                            if (loadingScene.preLoadingComplete) {
                                if (requiresPostLoading) {
                                    ActivateAll();
                                    postLoadHandle = loadingScene.PostLoad();

                                    preloadCompleted = true;
                                } else if (loadingScene.minLoadDurationElapsed) {
                                    ActivateAll();
                                    loadingScene.UnloadAsync();

                                    preloadCompleted = true;
                                }
                            }
                        }
                        else {
                            ActivateAll();
                        }

                        break;

                    case LoadOperationState.Failed:
                        isAborted = true;
                        onComplete?.Invoke(false);
                        return false;
                }

                await Task.Yield();
            }

            BootStrapper.loader.sceneGroupLoaded?.Invoke(sceneGroup);

            if (useLoadingScreen && requiresPostLoading) {
                await postLoadHandle;
                while (!loadingScene.postLoadingCompleted || !loadingScene.minLoadDurationElapsed) {
                    await Task.Yield();
                }

                loadingScene.UnloadAsync();
            }

            onComplete?.Invoke(true);
            return true;
        }
    }
}