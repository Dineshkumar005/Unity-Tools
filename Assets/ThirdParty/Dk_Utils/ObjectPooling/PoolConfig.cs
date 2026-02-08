using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.ObjectPooling
{
    [System.Serializable]
    public class PoolConfig
    {
        [Header("Pool Settings")]
        [field: SerializeField] public string poolName { get; protected set; }
        public PooledObject prefab;
        public int initialSize = 10;
        public int maxSize = 100;
        public bool autoExpand = true;


        [Header("Behavior Settings")]
        public bool disableOnReturn = true;
        public bool isPersistent = false;
        public bool dontDestroyOnLoad = false;
        public bool resetTransformOnReturn = true;
        public bool reparentOnReturn = true;
        public Transform poolParent;

        public Func<PooledObject> create;
        public Action<GameObject> onCreateFunc;
        public Action<GameObject> OnEnable;
        public Action<GameObject> OnDisable;
        public Func<GameObject, bool> validateBeforeReturn;

        //[Header("Addressables Settings")]
        //public bool useAddressables = false;
        //public string addressableKey;
        //public bool releaseOnClear = true;

        [Header("Classification")]
        public List<string> tags = new List<string>();

        public PoolConfig(string poolName = default) {
            this.poolName = poolName;
        }
    }
}