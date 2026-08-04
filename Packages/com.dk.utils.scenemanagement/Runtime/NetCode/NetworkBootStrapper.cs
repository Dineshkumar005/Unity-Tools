#if HAS_NETCODE

using Unity.Netcode;

namespace Dk_Utils.SceneManagement {
    
    public class NetworkBootStrapper : NetworkBehaviour {

        public override void OnNetworkSpawn() {
            BootStrapper.instance.Initialize();

            if (IsSessionOwner || IsHost || IsServer) {
                SceneGroupLoader.sceneGroupLoadStateChanged += OnSceneGroupLoadStateChanged;
                SceneLoader.sceneLoadStateChanged += OnSceneLoadStateChanged; ;
            }
            else {
                foreach(var sceneGroups in BootStrapper.activeConfig.activeSceneGroups) {
                    sceneGroups.UnloadAsync();
                }
            }
        }

        private void OnSceneLoadStateChanged(SceneState state, BaseScene scene) {
            if (SceneGroupLoader.activeSceneGroupOperations.Count > 0) {
                return;
            }

            switch (state) {
                case SceneState.Loading:
                    LoadSceneOnClientRpc(GetSceneGroupName(scene), scene.name);
                    break;
                case SceneState.Unloading:
                    UnloadSceneOnClientRpc(GetSceneGroupName(scene), scene.name);
                    break;
            }
        }

        private void OnSceneGroupLoadStateChanged(LoadOperationState state, SceneGroup sceneGroup) {
            switch (state) {
                case LoadOperationState.Loading:
                    LoadSceneGroupOnClientRpc(sceneGroup.groupName);
                    break;
                case LoadOperationState.Unloading:
                    UnloadSceneGroupOnClientRpc(sceneGroup.groupName);
                    break;
            }
        }

        [Rpc(SendTo.NotMe)]
        private void LoadSceneGroupOnClientRpc(string sceneGroupName) {
            _ = SceneGroupLoader.LoadGroupByNameAsync(sceneGroupName);
        }

        [Rpc(SendTo.NotMe)]
        private void UnloadSceneGroupOnClientRpc(string sceneGroupName) {
            SceneGroupLoader.UnloadGroupByNameAsync(sceneGroupName);
        }

        [Rpc(SendTo.NotMe)]
        private void LoadSceneOnClientRpc(string sceneGroupName, string sceneName) {
            _ = SceneGroupLoader.LoadSceneByNameAsync(sceneGroupName, sceneName);
        }

        [Rpc(SendTo.NotMe)]
        private void UnloadSceneOnClientRpc(string sceneGroupName, string sceneName) {
            SceneGroupLoader.UnloadSceneByNameAsync(sceneGroupName, sceneName);
        }

        private string GetSceneGroupName(BaseScene baseScene) {
            var scene = baseScene as Scene;

            foreach(var sceneGroup in BootStrapper.activeConfig.sceneGroups) {
                if(sceneGroup.baseScenes.Contains(baseScene) || (scene != null && sceneGroup.scenes.Contains(scene))) {
                    return sceneGroup.groupName;
                }
            }

            return string.Empty;
        }
    }
}

#endif