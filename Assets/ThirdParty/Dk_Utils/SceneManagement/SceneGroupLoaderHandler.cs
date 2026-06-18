using System;
//using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement
{
    public class SceneGroupLoaderHandler
    {
        public SceneGroupLoader currentHandle;

        private SceneManagementConfig config;


        public Action<BaseScene> sceneLoaded { get; set; }
        public Action<BaseScene> sceneUnloaded { get; set; }

        public Action<SceneGroup> sceneGroupLoaded { get; set; }
        public Action<SceneGroup> sceneGroupUnloaded { get; set; }

        public Action<SceneGroup, SceneGroup> onSceneGroupChanged { get; set; }

        public SceneGroupLoaderHandler(SceneManagementConfig config)
        {
            this.config = config;
        }

        public void LoadGroup(string groupName, Action<bool> onComplete = null)
        {
            SceneGroup sceneGroup = null;
            foreach(var sg in config.sceneGroups) {
                if (sg.groupName == groupName) {
                    sceneGroup = sg;
                    break;
                }
            }

            LoadGroup(sceneGroup, onComplete);
        }

        public void LoadGroup(SceneGroup sceneGroup, Action<bool> onComplete = null)
        {
            if(currentHandle != null) {
                return;
            }

            if (config.activeSceneGroup == sceneGroup)
                return;

            Action<bool> wrapped = success =>
            {
                OnLoadCompleted(config.activeSceneGroup, success);
                onComplete?.Invoke(success);
            };

            currentHandle = sceneGroup.LoadAsync(wrapped);
        }

        private void OnLoadCompleted(SceneGroup previous, bool success) {
            if (success) {
                config.activeSceneGroup = currentHandle.sceneGroup;

                if(previous != null) {
                    previous.UnloadAsync();
                }


                onSceneGroupChanged?.Invoke(previous, config.activeSceneGroup);
            }
            else {
                Debug.Log("Unable to Load SceneGroup");
            }
            currentHandle = null;
        }
    }
}