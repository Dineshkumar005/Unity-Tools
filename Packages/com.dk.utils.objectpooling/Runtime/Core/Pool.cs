using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
//using UnityEngine.AddressableAssets;

namespace Dk_Utils.ObjectPooling {
    internal class Pool {

        public PoolConfig config { get; private set; }

        public Pool() {
            config = new PoolConfig();
        }

        public Pool(PoolConfig config) {
            this.config = config.Clone();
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
                if (config.poolParent == null) {
                    config.poolParent = new GameObject($"{alias}").transform;
                    config.poolParent.parent = config.dontDestroyOnLoad ? PersistentPoolTransform : PoolTransform;
                }
                return config.poolParent;
            }
        }

        protected int currentPoolSize => pool.Count + usedObjects.Count;
        private readonly Queue<PooledObject> pool = new Queue<PooledObject>();
        private readonly HashSet<PooledObject> usedObjects = new HashSet<PooledObject>();

        public Dictionary<object, int> requestRegister = new Dictionary<object, int>();

        private bool poolCreated = false;

        public void RegisterRequest(object request, PoolConfig config) {
            if (requestRegister.ContainsKey(request)) {
                requestRegister[request] = config.initialSize;
            }
            else {
                requestRegister.Add(request, config.initialSize);
            }

            this.config.UpdateConfig(config);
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
            if (!poolCreated) {
                Debug.LogError($"Pool for alias {alias} has not been created yet. Call CreatePool() first.");
                return false;
            }

            int newPoolSize = 0;
            foreach (var v in requestRegister.Values) {
                newPoolSize += v;
            }

            if (newPoolSize > currentPoolSize) {
                config.initialSize = newPoolSize;
                return FillPool(Mathf.Max(config.maxSize, newPoolSize));
            }
            return true;
        }

        public virtual void CollectObjects(Scene scene) {
            if (usedObjects.Count > 0) {
                foreach (var obj in usedObjects) {
                    if (obj != null) {
                        obj.Release();
                    }
                }
                usedObjects.Clear();
            }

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

            if (config.prefab != null) {
                var handle = GameObject.InstantiateAsync<PooledObject>(config.prefab, size - currentPoolSize, parent);
                handle.WaitForCompletion();
                if (handle.isDone) {
                    foreach (var po in handle.Result) {
                        instances.Push(po);
                    }
                }
            }
            else if (config.create == null) {
                Debug.LogWarning("Prefab not found to create object pool " + alias);
                return false;
            }

            for (int i = currentPoolSize; i < size; i++) {
                var obj = instances.Count > 0 ? instances.Pop() : config?.create?.Invoke();

                if (obj != null) {
                    config.onCreateFunc?.Invoke(obj.gameObject);

                    obj.Initialize(this);
                    obj.Reset();

                    obj.transform.SetParent(parent, false);
                    //obj.gameObject.SetActive(!config.disableOnReturn);
                    obj.pool = this;
                    pool.Enqueue(obj);

                    //if (config.dontDestroyOnLoad) {
                    //    GameObject.DontDestroyOnLoad(obj.gameObject);
                    //}
                    // re-parenting it into pool parent will prevent from destory
                }
                else {
                    Debug.LogError($"Failed to create object for alias: {alias}. The create function returned null.");
                    return false;
                }
            }

            return true;
        }

        public GameObject GetPooledObject(Vector3 position, Quaternion rotation, bool active) {
            if (!poolCreated) {
                CreatePool();
            }



            if (pool.Count > 0) {
                PooledObject obj = GetNextObject();

                if (obj != null) {
                    SetupObject(obj, position, rotation, active);
                    return obj.gameObject;
                }
            }

            if (config.maxSize > currentPoolSize || config.autoExpand) {
                return CreateNew(position, rotation, active);
            }
            else {
                Debug.LogWarning($"Max pool size reached for alias: {alias}. Cannot create new objects.");
            }

            //Debug.LogWarning($"No available objects in the pool for alias: {alias}");
            return null;
        }

        private void SetupObject(PooledObject obj, Vector3 position, Quaternion rotation, bool active) {
            obj.transform.position = position;
            obj.transform.rotation = rotation;

            obj.gameObject.SetActive(active);
            obj.transform.SetParent(null);

            usedObjects.Add(obj);
            obj.pool = this;

            obj.Reset();
            obj.Spawn();
        }

        private PooledObject GetNextObject() {
            PooledObject obj = null;
            do {
                obj = pool.Dequeue();
            } while (obj == null || pool.Count > 0);
            return obj;
        }

        private GameObject CreateNew(Vector3 position, Quaternion rotation, bool active) {
            var newObj = config.prefab ? GameObject.Instantiate(config.prefab) : config.create?.Invoke();

            if (newObj != null) {
                config.onCreateFunc?.Invoke(newObj.gameObject);
                newObj.Initialize(this);

                SetupObject(newObj, position, rotation, active);

                return newObj.gameObject;
            }
            else {
                Debug.LogError($"Failed to create object for alias: {alias}. The create function returned null.");
                return null;
            }
        }

        public bool ResetObjectPool() {
            if (usedObjects.Count > 0) {

                foreach (var obj in usedObjects) {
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
            ReleasePooledObject(pooledObject);
        }

        public void ReleasePooledObject(PooledObject pooledObject) {
            if (pooledObject != null && usedObjects.Remove(pooledObject)) {
                pooledObject.Release();

                config.OnDisable?.Invoke(pooledObject.gameObject);
                if (config.resetTransformOnReturn) {
                    pooledObject.transform.localPosition = Vector3.zero;
                    pooledObject.transform.localRotation = Quaternion.identity;
                    pooledObject.transform.localScale = Vector3.one;
                }
                if (config.reparentOnReturn) {
                    pooledObject.transform.SetParent(parent, false);
                }
                //pooledObject.gameObject.SetActive(!config.disableOnReturn);
            }
            else {
                Debug.LogWarning($"Object {pooledObject.name} is not in use or does not belong to this pool.");
            }
        }

        internal void AddObjectToPool(PooledObject pooledObject) {
            if (!poolCreated) {
                Debug.LogError($"Pool for alias {alias} has not been created yet. Call CreatePool() first.");
                return;
            }

            pool.Enqueue(pooledObject);
        }

        public void AddToPool(PooledObject pooledObject) {
            if (!poolCreated) {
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
                //pooledObject.gameObject.SetActive(!config.disableOnReturn);
            }
        }

        public void Dispose() {
            if (!poolCreated) {
                return;
            }

            foreach (var obj in usedObjects) {
                obj?.Release();
            }

            while (pool.Count > 0) {
                GameObject.DestroyImmediate(pool.Dequeue());
            }

            if (config.dontDestroyOnLoad) {
                GameObject.DestroyImmediate(parent);
            }
            else {
                GameObject.Destroy(parent);
            }

            requestRegister.Clear();
        }
    }
}