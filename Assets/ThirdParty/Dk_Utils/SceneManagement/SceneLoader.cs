using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement {
    public class SceneLoader {
        internal static SceneLoadHandle Load(BaseScene scene, bool allowSceneActivation = false, bool reload = false, Action<bool> onComplete = null) {
            SceneLoadHandle handle = new SceneLoadHandle(scene, onComplete);
            switch (scene.state) {
                case SceneState.Loading:
                case SceneState.Loaded:
                    return scene.loadOperation;

                case SceneState.Active:
                    if (!reload)
                        return null;
                    break;

                default:
                    break;
            }
            scene.loadOperation = handle;
            _ = scene.useAddressables ? LoadWithAddressables(scene, handle, allowSceneActivation, reload) : LoadWithSceneManager(scene, handle, allowSceneActivation, reload);
            return handle;
        }

        private static async Task LoadWithAddressables(BaseScene scene, SceneLoadHandle handle, bool allowSceneActivation = false, bool reload = false) {
            if (scene.state == SceneState.Active) {
                if (!reload) {
                    handle.Fail();
                    return;
                }
                _ = SceneManager.UnloadSceneAsync(scene.name);
            }

            scene.state = SceneState.Loading;

            var loadOperation = Addressables.LoadSceneAsync(scene.name, LoadSceneMode.Additive, false);
            if (!loadOperation.IsValid()) {
                Debug.LogError($"Unable to load scene {scene.name}");
                handle.Fail();
                return;
            }

            while (!loadOperation.IsDone) {
                handle.downloadStatus = loadOperation.GetDownloadStatus();
                handle.progress = loadOperation.PercentComplete;

                if (loadOperation.PercentComplete >= 1) {
                    scene.state = SceneState.Loaded;
                    break;
                }
                await Task.Yield();
            }

            handle.downloadStatus = loadOperation.GetDownloadStatus();

            if (loadOperation.Status == AsyncOperationStatus.Succeeded) {
                handle.RaiseOnLoad(true);

                if (!allowSceneActivation && !handle.allowSceneActivation) {
                    while (!handle.allowSceneActivation) {
                        await Task.Yield();
                    }
                }

                AsyncOperation activationOpr = loadOperation.Result.ActivateAsync();
                
                while (activationOpr.isDone) {
                    await Task.Yield();
                }

                scene.unityScene = SceneManager.GetSceneByName(scene.name);

                scene.state = SceneState.Active;
                BootStrapper.loader.sceneLoaded?.Invoke(scene);

                handle.RaiseOnActivate();
                handle.Complete();
            }
            else {
                handle.isFailed = true;
                handle.RaiseOnLoad(false);
                handle.Fail();
            }

        }

        private static async Task LoadWithSceneManager(BaseScene scene, SceneLoadHandle handle, bool allowSceneActivation = false, bool reload = false) {
            if (scene.state == SceneState.Active) {
                if (!reload) {
                    handle.Fail();
                    return;
                }

                scene.UnloadAsync();
            }

            scene.state = SceneState.Loading;

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(scene.name, LoadSceneMode.Additive);
            if (loadOperation == null) {
                Debug.LogError($"Unable to load scene {scene.name}");
                handle.Fail();
                return;
            }

            loadOperation.allowSceneActivation = allowSceneActivation;

            //handle._priority = loadOperation.priority;
            //handle.onPriorityValueChange += (priority) =>
            //{
            //    loadOperation.priority = priority;
            //};

            handle.downloadStatus = new DownloadStatus() { IsDone = true };

            while (!loadOperation.isDone) {
                handle.progress = Mathf.Clamp01(loadOperation.progress / 0.9f);

                switch (scene.state) {
                    case SceneState.Loading:
                        if (loadOperation.progress >= 0.9f) {
                            handle.RaiseOnLoad(true);
                            scene.state = SceneState.Loaded;
                        }

                        break;
                    case SceneState.Loaded when !loadOperation.allowSceneActivation:
                        loadOperation.allowSceneActivation = allowSceneActivation || handle.allowSceneActivation;
                        break;
                    default:
                        break;
                }

                await Task.Yield();
            }

            if (loadOperation.isDone && loadOperation.progress == 1) {
                scene.unityScene = SceneManager.GetSceneByName(scene.name);

                scene.state = SceneState.Active;
                BootStrapper.loader.sceneLoaded?.Invoke(scene);

                handle.RaiseOnActivate();
                handle.Complete();
            }
            else {
                handle.isFailed = true;
                handle.RaiseOnLoad(false);
                handle.Fail();
            }

        }
    }
}