using Dk_Utils.Attributes;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dk_Utils.SceneManagement {

    [CreateAssetMenu(fileName = "Scene Registry", menuName = "Dk_Utils/Scene Management/Scene Registry")]
    public class SceneRegistry : ScriptableObject {

        #region instance

        private static SceneRegistry _instance;
        private static SceneRegistry instance {
            get {
                if (_instance == null) {
                    Initialize();
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() {
            if(CreateStaticInstance()){
                BuildRegistry();
            }
        }

        private static bool CreateStaticInstance() {
            if (_instance == null) {
                _instance = Resources.Load<SceneRegistry>("Scenes/Scene Registry");
                if (_instance == null) {

#if UNITY_EDITOR
                    if (!Application.isPlaying) {
                        _instance = ScriptableObject.CreateInstance<SceneRegistry>();
                        _instance.name = "Scene Registry";
                        UnityEditor.AssetDatabase.CreateAsset(_instance, "Assets/Resources/Scenes/Scene Registry");
                    }
#else
                    Debug.LogError("QuestDatabase not found. Please ensure the asset 'Scenes/Scene Registry' exists at Resources folder");
#endif
                }
            }
            return _instance != null;
        }

        #endregion


        [SerializeField] internal List<SceneData> sceneList = new List<SceneData>();
        internal Dictionary<string, SceneData> lookupCache = new Dictionary<string, SceneData>();

        private static void BuildRegistry() {
            instance.lookupCache = new();
            foreach (var sceneData in instance.sceneList) {
                instance.lookupCache[sceneData.guid] = sceneData;
            }
        }

        internal static SceneData GetSceneData(string guid) {
            return instance.lookupCache.GetValueOrDefault(guid, null);
        }
    }
}
