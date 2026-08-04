#if HAS_ADDRESSABLES
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement {
    public partial class SceneLoader {

        private static async Task LoadWithAddressables(SceneLoadHandle handle, bool allowSceneActivation = false, bool reload = false) {

            try {
                if (handle.scene.state == SceneState.Active) {
                    if (!reload) {
                        handle.Fail();
                        return;
                    }
                    _ = SceneManager.UnloadSceneAsync(handle.scene.name);
                }


                AsyncOperationHandle downloadHandle = Addressables.DownloadDependenciesAsync(handle.scene.path);

                while (!downloadHandle.IsDone) {
                    handle.downloadStatus = downloadHandle.GetDownloadStatus();
                    handle.progress = downloadHandle.PercentComplete;
                    await Task.Yield();
                }


                handle.scene.state = SceneState.Loading;
                sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);


                var loadOperation = Addressables.LoadSceneAsync(handle.scene.path, LoadSceneMode.Additive, false);
                if (!loadOperation.IsValid()) {
                    Debug.LogError($"Unable to load scene {handle.scene.name}");
                    handle.Fail();
                    return;
                }

                handle.downloadStatus = loadOperation.GetDownloadStatus();
                SceneTracker.RequestNextScene(handle.scene);

                while (!loadOperation.IsDone) {
                    await Task.Yield();
                }

                if (loadOperation.Status == AsyncOperationStatus.Succeeded) {
                    handle.scene.state = SceneState.Loaded;
                    handle.RaiseOnLoad(true);
                    handle.scene.addressableHandle = loadOperation;

                    if (!allowSceneActivation && !handle.allowSceneActivation) {
                        while (!handle.allowSceneActivation) {
                            await Task.Yield();
                        }
                    }

                    AsyncOperation activationOpr = loadOperation.Result.ActivateAsync();
                    sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);

                    while (!activationOpr.isDone) {
                        await Task.Yield();
                    }

                    if (handle.scene.buildIndex != -1) {
                        handle.scene.unityScene = SceneManager.GetSceneByBuildIndex(handle.scene.buildIndex);
                    }

                    handle.scene.state = SceneState.Active;
                    sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);

                    handle.RaiseOnActivate();
                    handle.Complete();
                }
                else {
                    handle.isFailed = true;
                    handle.RaiseOnLoad(false);
                    handle.Fail();
                }
            }
            catch (Exception e) {
                Debug.LogException(e);
                throw e;
            }
        }


        public static async Task UnloadSceneAsyncWithAddressables(BaseScene scene) {
            if(scene==null || !scene.useAddressables) {
                return;
            }

            try {
                if (scene.state == SceneState.UnLoaded) {
                    return;
                }

                if (scene.state == SceneState.Loading) {
                    scene.loadOperation.allowSceneActivation = true;
                    await scene.loadOperation;
                }

                if (scene.state == SceneState.Unloading) {
                    if (scene.addressableHandle.IsValid()) {
                        while (!scene.addressableHandle.IsDone) {
                            await Task.Yield();
                        }
                    }
                    else
                        await scene.unloadOperation;
                }
                else {
                    await StartUnloadWithAddressables(scene);
                }
            }
            catch (Exception e) {
                Debug.LogException(e);
                throw e;
            }
            finally {
                scene.state = SceneState.UnLoaded;
                scene.unityScene = null;
                sceneLoadStateChanged?.Invoke(scene.state, scene);

                if (scene.addressableHandle.IsValid()) {
                    scene.addressableHandle.Release();
                }
            }
        }


        private static async Task<bool> StartUnloadWithAddressables(BaseScene scene) {
            scene.state = SceneState.Unloading;
            sceneLoadStateChanged?.Invoke(scene.state, scene);

            if (scene.addressableHandle.IsValid()) {
                var unloadOperation = Addressables.UnloadSceneAsync(scene.addressableHandle, false);
                if (!unloadOperation.IsValid()) {
                    Debug.LogError($"Unable to unload scene {scene.name}.");
                }

                scene.addressableHandle.Release();
                scene.addressableHandle = unloadOperation;
                while (!unloadOperation.IsDone) {
                    await Task.Yield();
                }

                if (unloadOperation.Status != AsyncOperationStatus.Succeeded) {
                    Debug.LogError($"Unable to unload scene {scene.name}.");
                    return false;
                }
            }

            return true;
        }
    }
}
#endif