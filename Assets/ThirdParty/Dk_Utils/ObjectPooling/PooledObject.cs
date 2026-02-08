using System;
using UnityEngine;

namespace Dk_Utils.ObjectPooling
{
    public class PooledObject : MonoBehaviour
    {
        [SerializeField] private string defaultPoolName;
        public Action initialized;
        public Action reset;

        public bool isBeingUsed { get; private set; } = false;
        public bool isInPool { get; private set; } = false;

        public bool returnToPoolOnDisable = true;

        internal Pool pool;

        private bool isQuitting;


        private void Awake() {
            if(pool == null) {
                pool = ObjectPool.GetOrCreatePool(this, defaultPoolName, gameObject);

                isInPool = false;
                isBeingUsed = true;

                pool.AddObjectToPool(this);
            }
        }

        public void Use() {
            isBeingUsed = true;
            isInPool = false;
        }

        public void Release() {
            if (isBeingUsed) {
                ReturnToPool();
                Reset();
                gameObject.SetActive(false);
            }
        }

        private void Reset() {
            reset?.Invoke();
            isBeingUsed = false;
            isInPool = true;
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

        private void OnApplicationQuit() {
            isQuitting = true;
        }

        private void OnDisable() {
            if (isQuitting) {
                return;
            }

            if (returnToPoolOnDisable) {
                ReturnToPool();
            }
        }

        public static void Release(GameObject gameObject) {
            if(gameObject.TryGetComponent(out PooledObject pooledObject)) {
                pooledObject.Release();
            }
        }
    }
}