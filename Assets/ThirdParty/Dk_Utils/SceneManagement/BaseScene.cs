using Dk_Utils.EditorTools;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;



//#if UNITY_EDITOR
//using UnityEditor;
//#endif

namespace Dk_Utils.SceneManagement
{
    [System.Serializable]
    public abstract class BaseScene
    {
//#if UNITY_EDITOR
//        [SerializeField] internal SceneAsset sceneAsset;
//#endif

        public bool useAddressables;

        [HideInInspector] public string name;
        [HideInInspector] public string addressablesPath;
        //[HideInInspector] 
        public string guid;

        public Nullable<UnityEngine.SceneManagement.Scene> unityScene { get; internal set; } = null;

        [field: SerializeField] public SceneState state { get; internal set; }
        public SceneLoadHandle loadOperation;

        public bool IsActive() {
            return state == SceneState.Active;
        }

        public bool IsValid()
        {
            return useAddressables
                ? !string.IsNullOrEmpty(addressablesPath)
                : !string.IsNullOrEmpty(name);
        }

        internal virtual SceneLoadHandle LoadAsync(bool allowSceneActivation = true, Action<bool> onComplete = null)
        {
            if (!IsValid()) {
                Debug.Log("Scene is Invalid");
                return null;
            }

            return SceneLoader.Load(this, allowSceneActivation, false, onComplete);
        }

        public virtual void UnloadAsync()
        {
            if (!IsValid() || state == SceneState.NotLoaded) {
                Debug.Log("Scene is Invalid");
                return;
            }

            switch (state) {
                case SceneState.NotLoaded:
                    return;

                case SceneState.Active:
                case SceneState.Loaded:
                    break;

                case SceneState.Loading:
                    Debug.LogError($"Unable to unload scene {name} while loading.");
                    loadOperation.allowSceneActivation = true;
                    loadOperation.onComplete += (e) =>  BeginUnload();
                    return;
            }

            BeginUnload();
        }

        protected virtual void BeginUnload() {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(name);
            if (unloadOperation == null) {
                Debug.LogError($"Unable to unload scene {name}.");
                return;
            }

            state = SceneState.NotLoaded;
            unityScene = null;

            unloadOperation.completed += (opr) => {
                BootStrapper.loader.sceneUnloaded?.Invoke(this);
            };
        }
    }
}