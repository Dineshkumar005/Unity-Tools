using System;
using UnityEngine;

namespace Dk_Utils.ObjectPooling
{
    public class PooledObject : MonoBehaviour
    {
        [SerializeField] private string defaultPoolName;
        public Action initialized;
        public Action reset;

        public bool isInPool { get; private set; } = false;
        internal Pool pool;


        //public bool returnToPoolOnDisable = true;
        //public bool isBeingUsed { get; private set; } = false;
        //private bool isQuitting;


        private void Awake() {
            defaultPoolName = string.IsNullOrEmpty(defaultPoolName) ? gameObject.name : defaultPoolName;

            if(pool == null) {
                pool = ObjectPool.GetOrCreatePool(this, defaultPoolName, gameObject);

                isInPool = false;
                //isBeingUsed = true;

                pool.AddObjectToPool(this);
            }
        }

        public void Use() {
            //isBeingUsed = true;
            isInPool = false;
        }

        public void Release() {
            if (!isInPool) { // isBeingUsed
                ReturnToPool();
                Reset();
                gameObject.SetActive(false);
            }
        }

        private void Reset() {
            reset?.Invoke();
            isInPool = true;
            //isBeingUsed = false;
        }

        public void ReturnToPool() {
            if (pool == null) {
                Debug.LogError("PooledObjectManager is not set.");
                return;
            }

            if (!isInPool) {
                pool.AddToPool(this);
            }
        }

        //private void OnApplicationQuit() {
        //    isQuitting = true;
        //}

        //private void OnDisable() {
        //    if (isQuitting) {
        //        return;
        //    }

        //    if (returnToPoolOnDisable) {
        //        ReturnToPool();
        //    }
        //}

        internal void OnParticleSystemStopped() {
            Release();
        }

        public static void Release(GameObject gameObject) {
            if(gameObject.TryGetComponent(out PooledObject pooledObject)) {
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