using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;


#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Dk_Utils.ObjectPooling {
    [CreateAssetMenu(fileName = "ObjectPool", menuName = "Dk_Utils/Object Pooling/Object Pool")]
    public partial class ObjectPool : ScriptableObject {
        private static ObjectPool _instance;
        private static ObjectPool instance {
            get {
                if (_instance == null) {
                    CreateStaticInstance();
                }
                return _instance;
            }
        }

        private readonly Dictionary<string, Pool> poolDictionary = new();

        //public static IReadOnlyCollection<string> Pools => instance.poolDictionary.Keys.ToList().AsReadOnly();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() {
            if (CreateStaticInstance()) {
                SceneManager.sceneUnloaded += OnSceneUnloaded;
                Application.quitting += OnApplicationQuit;

                InitializePools();
            }
        }

        private static bool CreateStaticInstance() {
            if (_instance == null) {
                _instance = Resources.Load<ObjectPool>("ObjectPool");
                if (_instance == null) {
                    Debug.LogError("ObjectPool not found. Please create an ObjectPool asset.");
                }
            }
            return _instance != null;
        }

        private static void OnSceneUnloaded(Scene current) {
            _poolsToDestroy.Clear();

            foreach (var key in instance.poolDictionary.Keys) {
                var pool = instance.poolDictionary[key];
                if (!pool.config.dontDestroyOnLoad) {
                    _poolsToDestroy.Add(key);
                    continue;
                }

                pool.CollectObjects(current);
            }

            foreach (var alias in _poolsToDestroy) {
                DisposePool(alias);
            }
        }

        private static void InitializePools() {
            foreach (var config in instance.poolConfigs) {
                CreateObjectPool(instance, config);
            }
        }

        public static void CreateObjectPool(object requester, PoolConfig config) {
            if (!IsGetAvailable()) {
                return;
            }

            if (string.IsNullOrWhiteSpace(config.poolName)) {
                Debug.Log("Unable to create Pool.Pool name is Empty!");
                return;
            }

            if (instance.poolDictionary.ContainsKey(config.poolName)) {
                instance.poolDictionary[config.poolName].RegisterRequest(requester, config);
                return;
            }
            var pool = new Pool(config);
            pool.CreatePool();
            pool.RegisterRequest(requester, config);
            instance.poolDictionary[config.poolName] = pool;
        }

        internal static Pool GetOrCreatePool(object requester, string alias, GameObject gameObject) {
            Pool pool = null;
            if (instance.poolDictionary.TryGetValue(alias, out pool)) {
                return pool;
            }

            PooledObject pooledObject = gameObject.GetComponent<PooledObject>();
            if (pooledObject == null) {
                pooledObject = gameObject.AddComponent<PooledObject>();
                return null;
            }

            PoolConfig config = new PoolConfig(alias) {
                prefab = pooledObject,
                initialSize = instance.defaultPoolSize,
                maxSize = 100,
                autoExpand = true,
                //disableOnReturn = true,
                //isPersistent = false,
                dontDestroyOnLoad = false,
                resetTransformOnReturn = true,
                reparentOnReturn = true
            };

            pool = new Pool(config);
            instance.poolDictionary[alias] = pool;
            if (pool.CreatePool()) {
                pool.RegisterRequest(requester, config);
                return pool;
            }
            else {
                instance.poolDictionary.Remove(alias);
            }

            return null;
        }

        public static GameObject GetOrCreateObjectPool(object requester, string alias, GameObject gameObject) {
            if (!IsGetAvailable()) {
                return null;
            }

            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                return pooledObjectManager.GetPooledObject(Vector3.zero, Quaternion.identity, true);
            }

            var pool = GetOrCreatePool(requester, alias, gameObject);
            return pool.GetPooledObject(Vector3.zero, Quaternion.identity, true);
        }


        public static GameObject GetPooledObject(string alias, bool active = true) {
            return GetPooledObject(alias, Vector3.zero, Quaternion.identity, active);
        }

        public static T GetPooledObject<T>(string alias, Vector3 position, Quaternion rotation, bool active = true) where T : Component {
            if (!IsGetAvailable()) {
                return null;
            }

            if (instance.poolDictionary.TryGetValue(alias, out var pool)) {
                if (pool.isEmpty()) {
                    Debug.Log($"Pool limit Reached {alias}");
                    return default;
                }

                var obj = pool.GetPooledObject(position, rotation, active);
                if (obj == null) {
                    return null;
                }

                if (obj.TryGetComponent<T>(out var component)) {
                    return component;
                }

                Debug.LogError($"Pooled object with alias {alias} does not have component of type {typeof(T)}");
                return default;
            }

            Debug.LogError($"No object pool found with alias {alias}");
            return default;
        }

        public static GameObject GetPooledObject(string alias, Vector3 position, Quaternion rotation, bool active = true) {
            if (!IsGetAvailable()) {
                return null;
            }

            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                return pooledObjectManager.GetPooledObject(position, rotation, true);
            }

            Debug.LogError($"No object pool found with alias {alias}");
            return null;
        }

        public static T GetPooledObject<T>(string alias, bool active = true) where T : Component {
            return GetPooledObject<T>(alias, Vector3.zero, Quaternion.identity, active);
        }

        public static void ReleasePooledObject(string alias, GameObject obj) {
            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                pooledObjectManager.ReleasePooledObject(obj);
            }
            else {
                Debug.LogError($"No object pool found with alias {alias}");
            }
        }

        public static void DisposePool(string alias) {
            if (instance.poolDictionary.TryGetValue(alias, out var pool)) {
                pool?.Dispose();
                instance.poolDictionary.Remove(alias);
            }
        }

        internal static bool IsGetAvailable() {
            return !instance.isApplicationQuitting || !instance.preventGetOnQuit;
        }

        [SerializeField] private int defaultPoolSize = 10;
        [SerializeField] private List<PoolConfig> poolConfigs = new List<PoolConfig>();
        [SerializeField] private bool preventGetOnQuit;

        private static List<string> _poolsToDestroy = new();
        private bool isApplicationQuitting;

        private void OnEnable() {
            ClearPool();

#if UNITY_EDITOR
            EditorApplication.playModeStateChanged += e => {
                Application.quitting -= OnApplicationQuit;
                SceneManager.sceneUnloaded -= OnSceneUnloaded;

                if (e == PlayModeStateChange.ExitingEditMode) {
                    ClearPool();
                }
            };
#endif
        }

        private static void OnApplicationQuit() {
            instance.isApplicationQuitting = true;
        }

        private void OnDisable() {
            ClearPool();
        }

        private void Reset() {
            ClearPool();
        }

        private void ClearPool() {
            //foreach (var pool in poolDictionary) {
            //    pool.Value.Dispose();
            //}
            poolDictionary.Clear();
        }
    }

}