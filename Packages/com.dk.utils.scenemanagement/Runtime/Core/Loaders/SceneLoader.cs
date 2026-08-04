using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement {
    public partial class SceneLoader {

        public delegate void SceneLoadStateChangedDelegate(SceneState state, BaseScene scene);
        public static event SceneLoadStateChangedDelegate sceneLoadStateChanged;

        internal static SceneLoadHandle LoadSceneAsync(BaseScene scene, bool allowSceneActivation = false, bool reload = false, Action<bool> onComplete = null) {
            try {
                switch (scene.state) {
                    case SceneState.Loading:
                    case SceneState.Loaded:
                        //scene.loadOperation.allowSceneActivation = allowSceneActivation;
                        return scene.loadOperation;

                    case SceneState.Active:
                        if (!reload)
                            return null;
                        break;

                    default:
                        break;
                }
                SceneLoadHandle handle = new SceneLoadHandle(scene, onComplete);

                StartSceneLoad(allowSceneActivation, reload, handle);
                return handle;
            }
            catch (Exception e) {
                Debug.LogException(e);
                throw e;
            }
        }

        private static void StartSceneLoad(bool allowSceneActivation, bool reload, SceneLoadHandle handle) {
#if HAS_ADDRESSABLES
            var task = handle.scene.useAddressables ?
                                LoadWithAddressables(handle, allowSceneActivation, reload) :
                                LoadWithSceneManager(handle, allowSceneActivation, reload);
#else
            var task = LoadWithSceneManager(handle, allowSceneActivation, reload);
#endif
        }


        private static async Task LoadWithSceneManager(SceneLoadHandle handle, bool allowSceneActivation = false, bool reload = false) {
            try {
                if (handle.scene.state == SceneState.Active) {
                    if (!reload) {
                        handle.Fail();
                        return;
                    }

                    handle.scene.UnloadAsync();
                    await handle.scene.unloadOperation;
                }

                handle.scene.state = SceneState.Loading;
                sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);

                AsyncOperation loadOperation = !string.IsNullOrEmpty(handle.scene.path) ?
                    SceneManager.LoadSceneAsync(handle.scene.path, LoadSceneMode.Additive) :
                    handle.scene.buildIndex == -1 ?
                        SceneManager.LoadSceneAsync(handle.scene.name, LoadSceneMode.Additive) :
                        SceneManager.LoadSceneAsync(handle.scene.buildIndex, LoadSceneMode.Additive);

                if (loadOperation == null) {
                    Debug.LogError($"Unable to load scene {handle.scene.name}");
                    handle.Fail();
                    return;
                }

                loadOperation.allowSceneActivation = allowSceneActivation;
                if (allowSceneActivation) {
                    SceneTracker.RequestNextScene(handle.scene);
                }

                //handle._priority = loadOperation.priority;
                //handle.onPriorityValueChange += (priority) =>
                //{
                //    loadOperation.priority = priority;
                //};


#if HAS_ADDRESSABLES
                handle.downloadStatus = new UnityEngine.ResourceManagement.AsyncOperations.DownloadStatus() { IsDone = true };
#endif

                while (!loadOperation.isDone) {
                    handle.progress = Mathf.Clamp01(loadOperation.progress / 0.9f);

                    switch (handle.scene.state) {
                        case SceneState.Loading:
                            if (loadOperation.progress >= 0.9f) {
                                handle.RaiseOnLoad(true);
                                handle.scene.state = SceneState.Loaded;
                                sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);
                            }

                            break;
                        case SceneState.Loaded when !loadOperation.allowSceneActivation:
                            loadOperation.allowSceneActivation = allowSceneActivation || handle.allowSceneActivation;
                            SceneTracker.RequestNextScene(handle.scene);
                            break;
                    }

                    await Task.Yield();
                }

                if (loadOperation.isDone && loadOperation.progress == 1) {
                    handle.scene.state = SceneState.Active;

                    handle.Complete();
                    handle.RaiseOnActivate();
                    sceneLoadStateChanged?.Invoke(handle.scene.state, handle.scene);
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

        public static async Task UnloadSceneAsync(BaseScene scene) {
            if(scene == null) {
                return;
            }

            if (scene.useAddressables) {
#if HAS_ADDRESSABLES
                await UnloadSceneAsyncWithAddressables(scene);
#else
                Debug.LogError("Addressables package is not installed");
#endif
            } else {
                await UnloadWithSceneManager(scene);
            }

            
        }

        private static async Task UnloadWithSceneManager(BaseScene scene) {
            try {
                if (scene.state == SceneState.UnLoaded) {
                    return;
                }

                if (scene.state == SceneState.Loading) {
                    scene.loadOperation.allowSceneActivation = true;
                    await scene.loadOperation;
                }

                if (scene.state == SceneState.Unloading && scene.unloadOperation != null) {
                    await scene.unloadOperation;
                }
                else {
                    await StartUnloadWithSceneManager(scene);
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
            }

        }

        private static async Task<bool> StartUnloadWithSceneManager(BaseScene scene) {
            scene.state = SceneState.Unloading;
            sceneLoadStateChanged?.Invoke(scene.state, scene);

            var unloadOperation = SceneManager.UnloadSceneAsync(scene.name);
            if (unloadOperation == null) {
                Debug.LogError($"Unable to unload scene {scene.name}.");
                return false;
            }
            await unloadOperation;
            return true;
        }

        internal static void OnSceneUnloadedBySceneManager(BaseScene scene) {
            scene.state = SceneState.UnLoaded;
            sceneLoadStateChanged?.Invoke(scene.state, scene);
        }
    }
}