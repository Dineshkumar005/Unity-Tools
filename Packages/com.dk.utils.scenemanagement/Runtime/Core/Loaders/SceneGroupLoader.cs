using System;
using System.Collections.Generic;

//using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.SceneManagement {
    public class SceneGroupLoader {
        #region statics
        public delegate void SceneGroupLoadStateChangedDelegate(LoadOperationState loadOperation, SceneGroup sceneGroup);
        public static event SceneGroupLoadStateChangedDelegate sceneGroupLoadStateChanged;

        private static List<SceneGroup> _activeSceneGroupOperations;
        public static IReadOnlyList<SceneGroup> activeSceneGroupOperations {
            get { return _activeSceneGroupOperations.AsReadOnly(); }
        }

        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartTracking() {
            _activeSceneGroupOperations =  new List<SceneGroup>();
            sceneGroupLoadStateChanged += OnSceneGroupLoadStateChanged;
        }

        private static void OnSceneGroupLoadStateChanged(LoadOperationState loadOperation, SceneGroup sceneGroup) {
            switch (loadOperation) {
                case LoadOperationState.Loading:
                case LoadOperationState.Unloading:
                    if (!_activeSceneGroupOperations.Contains(sceneGroup)) {
                        _activeSceneGroupOperations.Add(sceneGroup);
                    }
                    break;
                case LoadOperationState.Unloaded:
                case LoadOperationState.Loaded:
                    _activeSceneGroupOperations.Remove(sceneGroup);
                    break;
            }
        }


        #endregion

        #region load

        private static SceneGroup GetSceneGroup(SceneManagementConfig config, string sceneGroupName) {
            SceneGroup sceneGroup = null;
            foreach (var sg in config.sceneGroups) {
                if (sg.groupName == sceneGroupName) {
                    sceneGroup = sg;
                    break;
                }
            }

            return sceneGroup;
        }

        public static async Task LoadGroupAsync(SceneManagementConfig config, string sceneGroupName, Action<bool> onComplete = null) {
            if (!config.IsActiveConfig()) {
                return;
            }


            var sceneGroup = GetSceneGroup(config, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            await LoadGroupAsync(config, sceneGroup, onComplete);
        }

        public static async Task LoadSceneByNameAsync(string sceneGroupName, string sceneName, Action<bool> onComplete = null) {
            var sceneGroup = GetSceneGroup(BootStrapper.activeConfig, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            if (sceneGroup.IsLoaded()) {
                var handle = await sceneGroup.LoadScene(sceneName);
                onComplete?.Invoke(!handle.isFailed);
            }
            else {
                await LoadGroupAsync(BootStrapper.activeConfig, sceneGroup, true, new[]{ sceneName }, onComplete);
            }
        }


        public static async Task LoadGroupByNameAsync(string sceneGroupName, Action<bool> onComplete = null) {
            var sceneGroup = GetSceneGroup(BootStrapper.activeConfig, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            await LoadGroupAsync(BootStrapper.activeConfig, sceneGroup, onComplete);

        }

        public static async Task LoadGroupByNameWithScenesAsync(string sceneGroupName, bool allDefaultScenes ,string[] sceneNames, Action<bool> onComplete = null) {
            var sceneGroup = GetSceneGroup(BootStrapper.activeConfig, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            await LoadGroupAsync(BootStrapper.activeConfig, sceneGroup, onComplete);

        }

        public static async Task LoadGroupAsync(SceneManagementConfig config, SceneGroup sceneGroup, Action<bool> onComplete = null) {
            await LoadGroupAsync(config, sceneGroup, true, null, onComplete);
        }
        
        public static async Task LoadGroupAsync(SceneManagementConfig config, SceneGroup sceneGroup, bool allDefaultScenes, string[] sceneNames, Action<bool> onComplete = null) {
            if (!config.IsActiveConfig()) {
                return;
            }

            var handle = new SceneGroupLoaderHandle(config, sceneGroup, allDefaultScenes, sceneNames, onComplete: onComplete);
            
            config.handles.Add(handle);

            await handle.task;
            var taskSuccess = handle.task.Result;
            if (taskSuccess) {
                config.activeSceneGroups.Add(sceneGroup);
            }
            else {
                Debug.Log("Unable to Load SceneGroup");
            }

            onComplete?.Invoke(taskSuccess);
            config.handles.Remove(handle);
            config.ValidateActiveGroups();
        }

        internal static async Task<bool> LoadSceneGroupAsync(SceneGroupLoaderHandle handle) {
            var useLoadingScreen = handle.transitionScene != null && handle.transitionScene.IsValid();

            if (useLoadingScreen) {
                await handle.transitionScene.LoadAsync();
            }

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Loading, handle.sceneGroup);
            bool requiresPostLoading = LoadScenes(handle);

            (bool activationCompleted, SceneLoadHandle postLoadHandle) =  await RunActivationLoop(handle, handle.sceneGroup, useLoadingScreen, requiresPostLoading);
            if (!activationCompleted) {
                sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Failed, handle.sceneGroup);
                return false;
            }

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.WaitingForActivation, handle.sceneGroup);
            await UnloadLoadingScreen(handle, useLoadingScreen, requiresPostLoading, postLoadHandle);

            handle.Complete(true);

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Loaded, handle.sceneGroup);
            return true;
        }

        private static bool LoadScenes(SceneGroupLoaderHandle handle) {
            bool requiresPostLoading = false;

            foreach (var scene in handle.sceneGroup.scenes) {

                if (handle.allowDefaultScenes) {
                    if (scene.loadOnStart && handle.AddSceneToLoad(scene)) {

                        if (scene.requiresPostLoading)
                            requiresPostLoading = true;
                    }
                }
                else if (handle.sceneNames?.Contains(scene.name) ?? false) {
                    if (handle.AddSceneToLoad(scene)) {

                        if (scene.requiresPostLoading)
                            requiresPostLoading = true;
                    }
                }

            }

            return requiresPostLoading;
        }

        public static async void UnloadSceneByNameAsync(string sceneGroupName, string sceneName) {
            var sceneGroup = GetSceneGroup(BootStrapper.activeConfig, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            sceneGroup.UnloadScene(sceneName);
        }

        internal static async void UnloadGroupByNameAsync(string sceneGroupName) {
            var sceneGroup = GetSceneGroup(BootStrapper.activeConfig, sceneGroupName);
            if (sceneGroup == null) {
                return;
            }

            UnloadGroupAsync(sceneGroup);
        }

        internal static async void UnloadGroupAsync(SceneGroup sceneGroup) {
            if (!sceneGroup.IsLoaded()) {
                return;
            }

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Unloading, sceneGroup);

            var unloadOperations = new List<Task>();


            foreach (BaseScene scene in sceneGroup.scenes) {
                scene.UnloadAsync();

                if (scene.unloadOperation != null)
                    unloadOperations.Add(scene.unloadOperation);
            }

            if (sceneGroup.transitionScene != null) {
                sceneGroup.transitionScene.UnloadAsync();

                if (sceneGroup.transitionScene.unloadOperation != null)
                    unloadOperations.Add(sceneGroup.transitionScene.unloadOperation);
            }

            await Task.WhenAll(unloadOperations);

            BootStrapper.activeConfig.activeSceneGroups.Remove(sceneGroup);
            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Unloaded, sceneGroup);
        }

        internal static async void ReloadSceneGroup(SceneGroup sceneGroup, Action<bool> onComplete = null) {
            if (!BootStrapper.activeConfig.sceneGroups.Contains(sceneGroup)) {
                return;
            }

            var config = BootStrapper.activeConfig;

            var activeSceneList = new List<string>();
            foreach(Scene scene in sceneGroup.scenes) {
                if (scene.IsActive()) {
                    activeSceneList.Add(scene.name);
                }
            }

            var handle = new SceneGroupLoaderHandle(config, sceneGroup, false, activeSceneList.ToArray(), true, onComplete: onComplete);
            config.handles.Add(handle);

            await handle.task;
            var taskSuccess = handle.task.Result;
            if (taskSuccess && !config.activeSceneGroups.Contains(sceneGroup)) {
                config.activeSceneGroups.Add(sceneGroup);
            }
            else if (!taskSuccess) {
                Debug.Log("Unable to Reload SceneGroup");
            }

            onComplete?.Invoke(taskSuccess);
            config.handles.Remove(handle);
        }

        internal static async Task<bool> ReloadSceneGroupAsync(SceneGroupLoaderHandle handle) {
            var sceneGroup = handle.sceneGroup;
            var config = handle.config;

            var useLoadingScreen = handle.transitionScene != null && handle.transitionScene.IsValid();

            if (useLoadingScreen) {
                await handle.transitionScene.LoadAsync(true);
            }

            if (sceneGroup.IsLoaded()) {
                sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Unloading, sceneGroup);
                var unloadOperations = new List<Task>();


                foreach (BaseScene scene in sceneGroup.scenes) {
                    scene.UnloadAsync();

                    if (scene.unloadOperation != null)
                        unloadOperations.Add(scene.unloadOperation);
                }

                await Task.WhenAll(unloadOperations);
                config.activeSceneGroups.Remove(sceneGroup);
                sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Unloaded, sceneGroup);
            }

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Loading, handle.sceneGroup);
            bool requiresPostLoading = LoadScenes(handle);
            (bool activationCompleted, SceneLoadHandle postLoadHandle) = await RunActivationLoop(handle, sceneGroup, useLoadingScreen, requiresPostLoading);
            if (!activationCompleted) {
                sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Failed, sceneGroup);
                return false;
            }

            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.WaitingForActivation, handle.sceneGroup);
            await UnloadLoadingScreen(handle, useLoadingScreen, requiresPostLoading, postLoadHandle);

            handle.Complete(true);
            sceneGroupLoadStateChanged?.Invoke(LoadOperationState.Loaded, sceneGroup);
            return true;
        }

        private static async Task UnloadLoadingScreen(SceneGroupLoaderHandle handle, bool useLoadingScreen, bool requiresPostLoading, SceneLoadHandle postLoadHandle) {
            if (useLoadingScreen) {
                if (requiresPostLoading) {
                    await postLoadHandle;

                    handle.transitionScene.UnloadAsync();
                }

                while (
                    (requiresPostLoading && !handle.transitionScene.postLoadingCompleted) ||
                    !handle.transitionScene.minLoadDurationElapsed) {

                    await Task.Yield();
                }

                if (handle.transitionScene.state != SceneState.UnLoaded) {
                    await handle.transitionScene.unloadOperation;
                }
            }
        }

        private static async Task<(bool success, SceneLoadHandle postLoadHandle)> RunActivationLoop(SceneGroupLoaderHandle handle, SceneGroup sceneGroup, bool useLoadingScreen, bool requiresPostLoading) {
            bool preloadCompleted = false;
            SceneLoadHandle postLoadHandle = null;

            while (!handle.AllDone) {
                switch (handle.State) {
                    case LoadOperationState.Loading:
                        break;

                    case LoadOperationState.WaitingForActivation:
                        if (useLoadingScreen) {
                            if (preloadCompleted) {
                                break;
                            }

                            if (handle.transitionScene == null || handle.transitionScene.preLoadingComplete) {
                                if (requiresPostLoading) {
                                    handle.ActivateAll();
                                    postLoadHandle = handle.transitionScene.PostLoad();

                                    preloadCompleted = true;
                                }
                                else if (handle.transitionScene.minLoadDurationElapsed) {
                                    handle.ActivateAll();
                                    _ = SceneLoader.UnloadSceneAsync(handle.transitionScene);

                                    preloadCompleted = true;
                                }
                            }
                        }
                        else {
                            handle.ActivateAll();
                        }

                        break;

                    case LoadOperationState.Failed:
                        handle.Complete(false);
                        return (false, null);
                }

                await Task.Yield();
            }

            return (true, postLoadHandle);
        }


        #endregion
    }
}