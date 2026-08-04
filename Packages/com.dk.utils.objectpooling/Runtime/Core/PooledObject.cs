using System;
using UnityEngine;

namespace Dk_Utils.ObjectPooling {
    public partial class PooledObject : MonoBehaviour {
        [SerializeField] private string defaultPoolName;
        public event Action onInitialized;
        public event Action onDespawn;
        public event Action onSpawn;
        public event Action onReset;

        public bool inPool { get; private set; } = false;
        public bool isQuitting { get; private set; } = false;

        internal Pool pool;

        //public bool returnToPoolOnDisable = true;
        //public bool isBeingUsed { get; private set; } = false;
        //private bool isQuitting;


        private void Awake() {
            defaultPoolName = string.IsNullOrEmpty(defaultPoolName) ? gameObject.name : defaultPoolName;

            if (pool == null) {
                pool = ObjectPool.GetOrCreatePool(this, defaultPoolName, gameObject);

                inPool = false;
                //isBeingUsed = true;

                pool.AddObjectToPool(this);

                Initialize(pool);
            }
        }

        internal void Initialize(Pool pool) {
            this.pool = pool;

            onInitialized?.Invoke();
        }

        public void Release() {
            if (!inPool) { // isBeingUsed
                ReturnToPool();
            }
        }

        public void Reset() {
            onReset?.Invoke();
            //isBeingUsed = false;
        }


        internal void Spawn() {
            inPool = false;
            onSpawn?.Invoke();
        }

        internal void Despawn() {
            onDespawn?.Invoke();
            inPool = true;
        }

        public void ReturnToPool() {
            if (pool == null) {
                Debug.LogError("PooledObjectManager is not set.");
                return;
            }


            if (!inPool) {
                Despawn();
                pool.AddToPool(this);
            }
        }

        private void OnApplicationQuit() {
            isQuitting = true;
        }

        internal void OnParticleSystemStopped() {
            Release();
        }

        public static void Release(GameObject gameObject) {
            if (gameObject.TryGetComponent(out PooledObject pooledObject)) {
                pooledObject.Release();
            }
        }

        internal void SetPoolName(string poolName) {
            defaultPoolName = poolName;
        }

        public string GetPoolName() {
            return pool.alias;
        }
    }
}