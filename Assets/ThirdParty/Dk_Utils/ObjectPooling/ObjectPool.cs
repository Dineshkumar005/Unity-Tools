using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace Dk_Utils.ObjectPooling
{
    [CreateAssetMenu(fileName = "ObjectPool", menuName = "Dk_Utils/Object Pooling/Object Pool")]
    public class ObjectPool : ScriptableObject
    {
        private static ObjectPool _instance;
        private static ObjectPool instance {
            get {
                if (_instance == null) {
                    _instance = Resources.Load<ObjectPool>("ObjectPool");
                    if (_instance == null) {
                        Debug.LogError("ObjectPool not found. Please create an ObjectPool asset.");
                    }
                }
                return _instance;
            }
        }

        private readonly Dictionary<string, Pool> poolDictionary = new();

        public static IReadOnlyCollection<string> Pools => instance.poolDictionary.Keys.ToList().AsReadOnly();

        public static void CreateObjectPool(object requester, PoolConfig config) {
            if (instance.poolDictionary.ContainsKey(config.poolName)) {
                instance.poolDictionary[config.poolName].RegisterRequest(requester, config.initialSize);
                return;
            }
            var pool = new Pool(config);
            pool.CreatePool();
            pool.RegisterRequest(requester, config.initialSize);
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
                disableOnReturn = true,
                isPersistent = false,
                dontDestroyOnLoad = false,
                resetTransformOnReturn = true,
                reparentOnReturn = true
            };

            pool = new Pool(config);
            instance.poolDictionary[alias] = pool;
            if (pool.CreatePool()) {
                pool.RegisterRequest(requester, config.initialSize);
                return pool;
            }
            else {
                instance.poolDictionary.Remove(alias);
            }

            return null;
        }

        public static GameObject GetOrCreateObjectPool(object requester, string alias, GameObject gameObject) {
            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                return pooledObjectManager.GetPooledObject(true);
            }

            var pool = GetOrCreatePool(requester, alias, gameObject);
            return pool.GetPooledObject(true);
        }


        public static GameObject GetPooledObject(string alias, bool active = true) {
            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                return pooledObjectManager.GetPooledObject(true);
            }

            Debug.LogError($"No object pool found with alias {alias}");
            return null;
        }

        public static T GetPooledObject<T>(string alias, Vector3 position, Quaternion rotation, bool active = true) where T : Component {
            var obj = GetPooledObject<T>(alias, active);
            if(obj != null) {
                obj.transform.position = position;
                obj.transform.rotation = rotation;
            }
            return obj;
        }

        public static T GetPooledObject<T>(string alias, bool active = true) where T : Component {
            if (instance.poolDictionary.TryGetValue(alias, out var pool)) {
                if (pool.isEmpty()) {
                    Debug.Log($"Pool limit Reached {alias}");
                    return default;
                }

                if(pool.GetPooledObject(true).TryGetComponent<T>(out var component)) {
                    return component;
                }

                Debug.LogError($"Pooled object with alias {alias} does not have component of type {typeof(T)}");
                return default;
            }

            Debug.LogError($"No object pool found with alias {alias}");
            return default;
        }

        public static void ReleasePooledObject(string alias, GameObject obj) {
            if (instance.poolDictionary.TryGetValue(alias, out var pooledObjectManager)) {
                pooledObjectManager.ReleasePooledObject(obj);
            }
            else {
                Debug.LogError($"No object pool found with alias {alias}");
            }
        }


        [SerializeField] private int defaultPoolSize = 10;

    }
}