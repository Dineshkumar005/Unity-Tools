using UnityEngine;

namespace Dk_Utils.Tools
{
    public abstract class ComponentSingleton<T> : MonoBehaviour where T : Component
    {
        protected static T _instance;

        public static T Instance {
            get {
                if (_instance == null) {
                    _instance = FindInstance() ?? CreateNewSingleton();
                }
                return _instance;
            }
        }

        public static bool Exists => _instance != null;

        protected void Awake() {
            if (_instance != null && _instance != this) {
                DestroyImmediate(gameObject);
                return;
            }

            _instance = this as T;
            DontDestroyOnLoad(gameObject);
            OnAwake();
        }

        protected virtual void OnAwake() { }

        public static T FindInstance() {
            return GameObject.FindAnyObjectByType<T>();
        }

        public static T CreateNewSingleton(string name = null) {
            if (string.IsNullOrEmpty(name)) {
                name = typeof(T).Name;
            }

            var go = new GameObject(name);
            var component = go.AddComponent<T>();

            if (Application.isPlaying) {
                DontDestroyOnLoad(go);
            }

            return component;
        }

        public static void DestroySingleton() {
            if (Exists) {
                DestroyImmediate(_instance.gameObject);
                _instance = null;
            }
        }
    }
}
