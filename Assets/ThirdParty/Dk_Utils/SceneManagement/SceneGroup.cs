using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.Threading.Tasks;
using System;
using Dk_Utils.EditorTools;





//#if UNITY_EDITOR
//using UnityEditor;
//#endif

namespace Dk_Utils.SceneManagement {
    [CreateAssetMenu(menuName = "Scene/Scene Group", order = 5)]
    public class SceneGroup : ScriptableObject {
        public string groupName;

        [SerializeReference, GenericList]
        public List<BaseScene> baseScenes = new();

        public List<Scene> scenes = new List<Scene>();
        public LoadingScene loadingScene;

        internal List<string> scenesNameList;
        private bool isInitialized = false;

        public Action<BaseScene> sceneLoaded;
        public Action<BaseScene> sceneUnloaded;

        public virtual void Initialize() {
            if (isInitialized) {
                return;
            }

            scenesNameList = new List<string>();
            foreach (BaseScene scene in scenes) {
                scenesNameList.Add(scene.name);
            }

            isInitialized = true;
        }

        public virtual SceneGroupLoader LoadAsync(Action<bool> onComplete = null) {
            return new SceneGroupLoader(this, onComplete);
        }

        public virtual void UnloadAsync() {
            foreach (BaseScene scene in scenes) {
                scene.UnloadAsync();
            }
            loadingScene.UnloadAsync();

            BootStrapper.loader.sceneGroupUnloaded?.Invoke(this);
        }

        public SceneLoadHandle LoadScene(string sceneName) {
            BaseScene scene = scenes.Find(x => x.name == sceneName);
            if (scene == null || scene.IsActive()) {
                return null;
            }
            return scene.LoadAsync();
        }

        public void UnloadScene(string sceneName) {
            BaseScene scene = scenes.Find(x => x.name == sceneName);
            scene.UnloadAsync();
        }


//#if UNITY_EDITOR
//        private void OnValidate() {

//            if (loadingScene.sceneAsset == null) {
//                loadingScene.name = string.Empty;
//                loadingScene.addressablesPath = string.Empty;
//                return;
//            }

//            loadingScene.name = loadingScene.sceneAsset.name;
//            string scenePath = AssetDatabase.GetAssetPath(loadingScene.sceneAsset);
//            if (loadingScene.useAddressables) {
//                loadingScene.addressablesPath = AddressablesHelper.GetAddressablePathFromAssetPath(scenePath);
//            }

//            if (!SceneHelper.IsSceneInBuild(scenePath)) {
//                Debug.LogWarning($"Scene {loadingScene.name} is not in build");
//            }

//            foreach (BaseScene scene in scenes) {
//                if (scene.sceneAsset == null) {
//                    scene.name = string.Empty;
//                    scene.addressablesPath = string.Empty;
//                    return;
//                }

//                scene.name = scene.sceneAsset.name;
//                scenePath = AssetDatabase.GetAssetPath(scene.sceneAsset);
//                if (scene.useAddressables) {
//                    scene.addressablesPath = AddressablesHelper.GetAddressablePathFromAssetPath(scenePath);
//                }
//                if (!SceneHelper.IsSceneInBuild(scenePath)) {
//                    Debug.LogWarning($"Scene {scene.name} is not in build");
//                }
//            }
//        }
//#endif
    }
}