using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityScene = UnityEngine.SceneManagement.Scene;


namespace Dk_Utils.SceneManagement {
    [System.Serializable]
    public abstract class BaseScene {

        #region fields

#if UNITY_EDITOR
        [SerializeField] internal  UnityEditor.SceneAsset sceneAsset;
#endif
        [SerializeField, HideInInspector] internal string guid = string.Empty;

        private SceneData cachedData;
        private SceneData data {
            get {
                if(cachedData == null || cachedData.guid != guid) {
                    cachedData = SceneRegistry.GetSceneData(guid);
                }
                return cachedData;
            }
        }


        public bool useAddressables { 
            get {
#if HAS_ADDRESSABLES
                return data != null ? data.useAddressables : false;
#else
                return false;
#endif
            } 
        }

        public string name { 
            get {
                return data != null ? data.name : string.Empty; 
            }  
        }

        public string path { 
            get {
                return data != null ? data.path : string.Empty;
            } 
        }

        public int buildIndex {  
            get { 
                return data != null ? data.buildIndex : -1;
            } 
        }

#endregion

        internal Nullable<UnityScene> unityScene { get; set; } = null;


        #region state
        [field: SerializeField] public SceneState state { get; internal set; }

        public SceneLoadHandle loadOperation { get; internal set; }
        public Task unloadOperation { get; internal set; }

        public bool IsActive() {
            return state == SceneState.Active;
        }

        public bool IsValid() {
            if (data == null) {
                return false;
            }

            if(buildIndex != -1){
                return true;
            }

            return useAddressables
                ? !string.IsNullOrEmpty(path)
                : !string.IsNullOrEmpty(name);
        }

        #endregion


        #region load/unload operations

        public virtual SceneLoadHandle LoadAsync(bool allowSceneActivation = true, Action<bool> onComplete = null) {
            if (!IsValid()) {
                Debug.Log("Scene is Invalid");
                return null;
            }

            return (loadOperation = SceneLoader.LoadSceneAsync(this, allowSceneActivation, false, onComplete));
        }

        public virtual void UnloadAsync() {
            if (!IsValid()) {
                Debug.Log("Scene is Invalid");
                return;
            }

            unloadOperation = SceneLoader.UnloadSceneAsync(this);
            //return (unloadOperation = SceneLoader.UnloadSceneAsync(this));
        }

        public virtual async void Reload() {
            if (!IsValid()) {
                Debug.Log("Scene is Invalid");
                return;
            }

            await SceneLoader.LoadSceneAsync(this, true, true);
        }



        #endregion
    }
}