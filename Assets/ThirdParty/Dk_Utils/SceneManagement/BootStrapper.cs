using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dk_Utils.SceneManagement
{
    public class BootStrapper : MonoBehaviour
    {
        private static BootStrapper instance;

        [SerializeField] private SceneManagementConfig _config;

        public static SceneManagementConfig config { get; private set; }
        public static SceneGroupLoaderHandler loader { get; private set; }



        void Awake()
        {
            instance = this;
            _config = _config.Clone();
            config = _config;
            config.Initialize();
            loader = new SceneGroupLoaderHandler(config);

            loader.LoadGroup(config.startUpSceneGroup);
        }
    }
}