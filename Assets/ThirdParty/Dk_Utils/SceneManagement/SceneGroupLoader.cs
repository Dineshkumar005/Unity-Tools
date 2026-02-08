using System;
using System.Collections.Generic;
using System.Linq;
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

        public float TotalProgress => loadingScenes.Count == 0
            ? 1f
            : loadingScenes.Average(o => o.loadOperation?.progress ?? (o.IsActive() ? 1f : 0f));

        public bool AllDone => loadingScenes.All(o => o.IsActive());

        public bool AnyFailed => loadingScenes.Any(s => s.loadOperation.isFailed);

        public bool isAborted { get; private set; } = false;

        public LoadOperationState State
        {
            get
            {
                if (AnyFailed) return LoadOperationState.Failed;
                if (AllDone) return LoadOperationState.Completed;
                if (loadingScenes.All(s => s.state == SceneState.Loaded || s.state == SceneState.Active)) return LoadOperationState.WaitingForActivation;
                return LoadOperationState.Loading;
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


            bool requiresPostLoading = loadingScenes.Any(s => s.requiresPostLoading);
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