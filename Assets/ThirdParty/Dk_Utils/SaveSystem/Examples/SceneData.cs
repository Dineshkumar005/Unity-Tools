using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.SaveSystem;

namespace Dk_Utils.SaveSystem.Examples
{
    public class SceneData : ScriptableObject
    {
        public string activeSceneName;
        public Dictionary<string, SceneInfo> sceneRegistry = new Dictionary<string, SceneInfo>();

        [System.Serializable]
        public class SceneInfo : ScriptableObject
        {
            public string sceneName;
            public Dictionary<string, BaseObjectData> data = new Dictionary<string, BaseObjectData>();
        }

        public SceneInfo GetSceneInfo(string sceneName) {
            if (sceneRegistry.ContainsKey(sceneName)) {
                return sceneRegistry[sceneName];
            }
            return null;
        }

        public void SetSceneInfo(SceneInfo sceneInfo) {
            sceneRegistry[sceneInfo.sceneName] = sceneInfo;
        }
    }
}