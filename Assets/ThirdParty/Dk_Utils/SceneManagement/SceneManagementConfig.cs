using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement
{
    [CreateAssetMenu(menuName = "Scene/SceneLoaderConfig")]
    public class SceneManagementConfig : ScriptableObject
    {
        public SceneGroup activeSceneGroup;

        [SerializeField] internal SceneGroup startUpSceneGroup;
        [SerializeField] internal List<SceneGroup> sceneGroups;

        public SceneManagementConfig Clone() {
            var confg = Instantiate(this);
            confg.startUpSceneGroup = Instantiate(startUpSceneGroup);
            confg.sceneGroups = sceneGroups.Select(x => Instantiate(x)).ToList();

            return confg;
        }

        public void Initialize() {
            startUpSceneGroup.Initialize();
            foreach(var sg in sceneGroups) {
                sg.Initialize();
            }
        }
    }

}
