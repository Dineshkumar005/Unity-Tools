using Dk_Utils.Attributes;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Dk_Utils.SceneManagement {
    [CreateAssetMenu(menuName = "Dk_Utils/Scene Management/Scene Loader Config")]
    public class SceneManagementConfig : ScriptableObject {
        public List<SceneGroup> activeSceneGroups {  get; private set; } = new List<SceneGroup>();

        [SerializeField, SelectFrom(sourceFieldName: nameof(sceneGroups))] internal List<int> startUpSceneGroups;
        [SerializeField] internal List<SceneGroup> sceneGroups;
        [SerializeField] internal bool singleActiveGroup;
        [SerializeField] internal TransitionScene defaultTransitionScene;

        internal List<SceneGroupLoaderHandle> handles = new();
        internal int activeGroupIndex = -1;

        public void SetSingleActiveGroup(bool singleActiveGroup) {
            if (singleActiveGroup) {
                ValidateActiveGroups();
            }

            this.singleActiveGroup = singleActiveGroup;
        }

        public SceneManagementConfig Clone() {
            var confg = Instantiate(this);
            confg.startUpSceneGroups = new List<int>(startUpSceneGroups);
            confg.sceneGroups = sceneGroups.Select(x => Instantiate(x)).ToList();

            return confg;
        }

        public void Initialize() {
            foreach (var sg in sceneGroups) {
                sg.Initialize();
            }
        }

        public bool IsActiveConfig() {
            return BootStrapper.activeConfig == this;
        }

        public virtual void Load() {
            if (singleActiveGroup) {
                if (startUpSceneGroups.Count > 0) {
                    if (singleActiveGroup) {
                        _ = SceneGroupLoader.LoadGroupAsync(this, sceneGroups[startUpSceneGroups[0]]);
                    }
                    else {
                        foreach (var index in startUpSceneGroups) {
                            _ = SceneGroupLoader.LoadGroupAsync(this, sceneGroups[index]);
                        }
                    }
                }
                else if (sceneGroups.Count > 0) {
                    _ = SceneGroupLoader.LoadGroupAsync(this, sceneGroups[0]);
                }
            }
        }


        public SceneGroup GetSingleActiveGroup() {
            if (activeGroupIndex == -1 || activeGroupIndex > activeSceneGroups.Count) {
                activeGroupIndex = activeSceneGroups.Count - 1;
            }

            return activeGroupIndex == -1 ? null : activeSceneGroups[activeGroupIndex];
        }

        public void SetSingleActiveGroup(int index) {
            activeGroupIndex = index;
            ValidateActiveGroups();
        }

        public void ValidateActiveGroups() {
            if (singleActiveGroup) {
                if (activeSceneGroups.Count > 1) {
                    for (int i = 0; i < activeSceneGroups.Count - 1; i++) {
                        activeSceneGroups[i].UnloadAsync();
                    }
                }
            }
        }

        internal void Unload() {
            foreach (var sceneGroup in activeSceneGroups) {
                sceneGroup.UnloadAsync();
            }
        }

        public IReadOnlyList<SceneGroup> GetSceneGroups() {
            return sceneGroups.AsReadOnly();
        }
    }
}
