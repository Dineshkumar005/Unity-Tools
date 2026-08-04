using Dk_Utils.Attributes;
using UnityEngine;

namespace Dk_Utils.SceneManagement {
    public class BootStrapper : MonoBehaviour {

        private static BootStrapper _instance;
        internal static BootStrapper instance {
            get {
                if (!_instance) {
                    FindAnyObjectByType<BootStrapper>().Initialize();
                }
                return _instance;
            }
        }
        public static SceneManagementConfig activeConfig { get; private set; }

        public static void SetActiveConfig(SceneManagementConfig config) {
            if (activeConfig != null && activeConfig != config) {
                activeConfig.Unload();
            }

            activeConfig = config;
            if (activeConfig) {
                activeConfig.Load();
            }
        }




        [SerializeField] private SceneManagementConfig config;
        void Awake() {
            Initialize();
        }

        internal void Initialize() {
            if(_instance == this) {
                return;
            }

            config = config.Clone();
            activeConfig = config;

            activeConfig.Initialize();
            activeConfig.Load();


            _instance = this;
        }

        private void OnDestroy() {
            if(_instance == this) {
                _instance = null;
            }
        }
    }
}