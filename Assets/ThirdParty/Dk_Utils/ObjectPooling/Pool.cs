using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
//using UnityEngine.AddressableAssets;
using UnityEngine.Pool;

namespace Dk_Utils.ObjectPooling
{
    internal class Pool
    {

        public PoolConfig config { get; private set; }

        public Pool() {
            config = new PoolConfig();
        }

        public Pool(PoolConfig config) {
            this.config = config;
        }

        public void UpdateConfig(PoolConfig config) {
            this.config = config;

            // Update existing pool if it exists
        }

        public string alias => config.poolName;


        private static Transform _poolTransform;
        private static Transform PoolTransform {
            get {
                if (_poolTransform == null) {
                    _poolTransform = new GameObject("Pool").transform;
                    _poolTransform.gameObject.SetActive(false);
                }
                return _poolTransform;
            }
        }

        private static Transform _persistentPoolTransform;
        private static Transform PersistentPoolTransform {
            get {
                if (_persistentPoolTransform == null) {
                    _persistentPoolTransform = new GameObject("Pool").transform;
                    _persistentPoolTransform.gameObject.SetActive(false);
                    GameObject.DontDestroyOnLoad(_persistentPoolTransform);
                }
                return _persistentPoolTransform;
            }
        }


        private Transform parent {
            get {
                if(config.poolParent == null) {
                    config.poolParent = new GameObject($"{alias}").transform;
                    config.poolParent.parent = config.isPersistent ? PersistentPoolTransform : PoolTransform;
                }
                return config.poolParent;
            }
        }

        protected int currentPoolSize => pool.Count + usedObjects.Count;
        private readonly Queue<PooledObject> pool = new Queue<PooledObject>();
        private readonly HashSet<PooledObject> usedObjects = new HashSet<PooledObject>();

        public Dictionary<object, int> requestRegister = new Dictionary<object, int>();

        private bool poolCreated = false;


        public void RegisterRequest(object request, int count) {
            if (requestRegister.ContainsKey(request)) {
                requestRegister[request] += count;
            }
            else {
                requestRegister.Add(request, count);
            }
            UpdatePool();
        }

        public bool isEmpty() {
            return currentPoolSize == config.maxSize && pool.Count == 0;
        }


        public bool CreatePool() {
            poolCreated = FillPool(config.initialSize);
            return poolCreated;
        }

        public bool UpdatePool() {
            if(!poolCreated) {
                Debug.LogError($"Pool for alias {alias} has not been created yet. Call CreatePool() first.");
                return false;
            }

            int newPoolSize = requestRegister.Values.Sum();

            if (newPoolSize > currentPoolSize) {
                config.initialSize = newPoolSize;
                return FillPool(newPoolSize);
            }
            return true;
        }


        private bool FillPool(int size) {

            //if (config.useAddressables) {
            //    config.prefab = Addressables.LoadAssetAsync<PooledObject>(config.addressableKey).WaitForCompletion();
            //    if (config.prefab == null) {
            //        Debug.LogError($"Failed to load prefab for alias: {alias} using Addressables with key: {config.addressableKey}");
            //        return false;
            //    }
            //}

            if (currentPoolSize >= size) {
                return true;
            }

            Stack<PooledObject> instances = new Stack<PooledObject>();
            
            if(config.prefab != null) {
                var handle = GameObject.InstantiateAsync<PooledObject>(config.prefab, size - currentPoolSize, parent);
                handle.WaitForCompletion();
                if (handle.isDone) {
                    foreach(var po in handle.Result) {
                        instances.Push(po);
                    }
                }
            }

            for (int i = currentPoolSize; i < size; i++) {
                var obj = instances.Pop() ?? config.create?.Invoke();

                if (obj != null) {
                    config.onCreateFunc?.Invoke(obj.gameObject);

                    obj.initialized?.Invoke();
                    obj.transform.SetParent(parent, false);
                    obj.gameObject.SetActive(!config.disableOnReturn);
                    obj.pool = this;
                    pool.Enqueue(obj);

                    //if (config.dontDestroyOnLoad) {
                    //    GameObject.DontDestroyOnLoad(obj.gameObject);
                    //}
                }
                else {
                    Debug.LogError($"Failed to create object for alias: {alias}. The create function returned null.");
                    return false;
                }
            }

            return true;
        }

        public GameObject GetPooledObject(bool active) {
            if (!poolCreated) {
                CreatePool();
            }

            if (pool.Count > 0) {
                var obj = pool.Dequeue();
                obj.gameObject.SetActive(active);
                usedObjects.Add(obj);
                obj.Use();
                obj.transform.SetParent(null);
                obj.pool = this;
                return obj.gameObject;
            }

            if (config.autoExpand && config.maxSize < currentPoolSize) {
                var newObj = config.prefab ?? config.create?.Invoke();

                if (newObj != null) {
                    config.onCreateFunc?.Invoke(newObj.gameObject);

                    newObj.initialized?.Invoke();
                    newObj.gameObject.SetActive(active);

                    if (config.dontDestroyOnLoad) {
                        GameObject.DontDestroyOnLoad(newObj.gameObject);
                    }

                    config.OnEnable?.Invoke(newObj.gameObject);

                    usedObjects.Add(newObj);
                    newObj.Use();
                    newObj.transform.SetParent(null);
                    return newObj.gameObject;
                }
                else {
                    Debug.LogError($"Failed to create object for alias: {alias}. The create function returned null.");
                }
                return newObj.gameObject;
            }
            else {
                Debug.LogWarning($"Max pool size reached for alias: {alias}. Cannot create new objects.");
            }

            Debug.LogWarning($"No available objects in the pool for alias: {alias}");
            return null;
        }

        public bool ResetObjectPool() {
            if (usedObjects.Count > 0) {
                foreach (var obj in usedObjects.ToArray()) {
                    if (obj != null) {
                        obj.Release();
                    }
                }
                usedObjects.Clear();
            }

            return true;
        }

        public void ReleasePooledObject(GameObject obj) {
            var pooledObject = obj.GetComponent<PooledObject>();
            if (pooledObject != null && usedObjects.Remove(pooledObject)) {
                pooledObject.Release();

                config.OnDisable?.Invoke(obj);
                if (config.resetTransformOnReturn) {
                    pooledObject.transform.localPosition = Vector3.zero;
                    pooledObject.transform.localRotation = Quaternion.identity;
                    pooledObject.transform.localScale = Vector3.one;
                }
                if (config.reparentOnReturn) {
                    pooledObject.transform.SetParent(parent, false);
                }
                pooledObject.gameObject.SetActive(!config.disableOnReturn);
            }
            else {
                Debug.LogWarning($"Object {obj.name} is not in use or does not belong to this pool.");
            }
        }

        internal void AddObjectToPool(PooledObject pooledObject) {
            if (!poolCreated) {
                Debug.LogError($"Pool for alias {alias} has not been created yet. Call CreatePool() first.");
                return;
            }

            if (pooledObject.isBeingUsed) {
                usedObjects.Add(pooledObject);
            }
            else {
                pool.Enqueue(pooledObject);
            }
        }

        public void AddToPool(PooledObject pooledObject) {
            if(!poolCreated) {
                Debug.LogError($"Pool for alias {alias} has not been created yet. Call CreatePool() first.");
                return;
            }


            if (usedObjects.Contains(pooledObject)) {
                usedObjects.Remove(pooledObject);
                pool.Enqueue(pooledObject);

                config.OnDisable?.Invoke(pooledObject.gameObject);
                if (config.resetTransformOnReturn) {
                    pooledObject.transform.localPosition = Vector3.zero;
                    pooledObject.transform.localRotation = Quaternion.identity;
                    pooledObject.transform.localScale = Vector3.one;
                }
                if (config.reparentOnReturn) {
                    pooledObject.transform.SetParent(parent, false);
                }
                pooledObject.gameObject.SetActive(!config.disableOnReturn);
            }
        }
    }
}