using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace Dk_Utils.SceneManagement {
    public partial class SceneTracker {

        [AutoStaticsCleanup]
        private static Dictionary<string, List<BaseScene>> sceneRequest = new();


        [AutoStaticsCleanup]
        private static HashSet<BaseScene> loadedScenes = new();


        [OnEnteringPlayMode]
        public static void Initialize() {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(UnityScene unityScene) {
            CleanLoadedScenes();

            BaseScene targetScene = null;

            foreach (var scene in loadedScenes) {
                if(scene.unityScene == unityScene) {
                    targetScene = scene;
                    break;
                }
            }

            if (targetScene != null) {
                UnloadScene(targetScene);
            }
        }

        private static void UnloadScene(BaseScene scene) {
            if (scene.state == SceneState.Unloading || scene.state == SceneState.UnLoaded) {
                loadedScenes.Remove(scene);
                return;
            }

            SceneLoader.OnSceneUnloadedBySceneManager(scene);
        }

        private static void CleanLoadedScenes() {
            loadedScenes.RemoveWhere(scene => scene == null);
        }

        private static void OnSceneLoaded(UnityScene unityScene, LoadSceneMode loadSceneMode) {
            var key = GetKeyFromUnityScene(unityScene);
            Debug.Log(key);
            if (sceneRequest.TryGetValue(key, out var queue)) {
                var scene = queue[0];

                scene.unityScene = unityScene;
                queue.RemoveAt(0);

                if (queue.Count <= 0) {
                    sceneRequest.Remove(key);
                }

                loadedScenes.Add(scene);
            }
        }

        internal static void RequestNextScene(BaseScene scene) {
            var key = GetKeyForScene(scene);

            if (sceneRequest.TryGetValue(key, out var queue)) {
                queue.Add(scene);
            }
            else {
                queue = new List<BaseScene>() { scene };
                sceneRequest[key] = queue;
            }
        }


        private static string GetKeyForScene(BaseScene scene) {
            return scene.buildIndex != -1 ?
                scene.buildIndex.ToString() : !string.IsNullOrEmpty(scene.path) ?
                    scene.path :
                    scene.name;
        }


        private static string GetKeyFromUnityScene(UnityScene scene) {
            return scene.buildIndex != -1 ?
                scene.buildIndex.ToString() : !string.IsNullOrEmpty(scene.path) ?
                    scene.path :
                    scene.name;
        }



        internal static void CancelRequest(BaseScene scene) {
            var key = GetKeyForScene(scene);
            if (sceneRequest.TryGetValue(key, out var queue)) {
                queue.Remove(scene);

                if (queue.Count <= 0) {
                    sceneRequest.Remove(key);
                }
            }
        }
    }
}