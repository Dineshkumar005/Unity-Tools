using Dk_Utils.Attributes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;


namespace Dk_Utils.SceneManagement {

    [CreateAssetMenu(menuName = "Dk_Utils/Scene Management/Scene Group")]
    public class SceneGroup : ScriptableObject {
        public string groupName;

        [SerializeReference, GenericList]
        public List<BaseScene> baseScenes = new();

        [SerializeField] public List<Scene> scenes = new List<Scene>();
        public TransitionScene transitionScene;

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

        public async Task LoadSAsync() {
            if (BootStrapper.activeConfig.sceneGroups.Contains(this)) {
                await SceneGroupLoader.LoadGroupAsync(BootStrapper.activeConfig, this);
            }
        }

        public virtual void UnloadAsync() {
            SceneGroupLoader.UnloadGroupAsync(this);
        }

        public virtual void Reload() {
            SceneGroupLoader.ReloadSceneGroup(this);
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

        public bool IsLoaded() {
            return BootStrapper.activeConfig?.activeSceneGroups?.Contains(this) ?? false;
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