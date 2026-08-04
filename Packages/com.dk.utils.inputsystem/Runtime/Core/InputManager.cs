using UnityEngine;

namespace Dk_Utils.InputSystem {
    public class InputManager : MonoBehaviour {
        public InputSourceManager inputSource;
        public string defaultActionMap = "Player";

        [SerializeField] private bool dontDestroyOnLoad = true;

        private void Awake() {
            if (dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);
            Initialize();
        }

        protected virtual void Initialize() {
            inputSource.Initialize();
            inputSource.RegisterService();
            inputSource.Enable(defaultActionMap);
        }

        private void OnDisable() {
            inputSource.UnregisterService();
            inputSource.Disable();
        }
    }
}