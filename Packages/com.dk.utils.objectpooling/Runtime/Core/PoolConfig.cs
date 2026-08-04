using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.ObjectPooling {
    [System.Serializable]
    public class PoolConfig {
        [Header("Pool Settings")]
        public string poolName;
        public PooledObject prefab;
        public int initialSize = 10;
        public int maxSize = 100;
        public bool autoExpand = true;


        [Header("Behavior Settings")]
        //public bool disableOnReturn = true;
        //public bool isPersistent = false;
        public bool dontDestroyOnLoad = false;
        public bool resetTransformOnReturn = true;
        public bool reparentOnReturn = true;
        public bool retutnToPoolOnSceneChange;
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

        public void UpdateConfig(PoolConfig config) {
            initialSize = Mathf.Max(initialSize, config.initialSize);
            maxSize = Mathf.Max(maxSize, config.maxSize);
            autoExpand = autoExpand || config.autoExpand;
            //disableOnReturn = disableOnReturn || config.disableOnReturn;
            //isPersistent = isPersistent || config.isPersistent;
            dontDestroyOnLoad = dontDestroyOnLoad || config.dontDestroyOnLoad;
            resetTransformOnReturn = resetTransformOnReturn || config.resetTransformOnReturn;
            reparentOnReturn = reparentOnReturn || config.reparentOnReturn;
            reparentOnReturn = retutnToPoolOnSceneChange || config.reparentOnReturn;
            poolParent = poolParent == null ? config.poolParent : poolParent;

            create = create ?? config.create;
            onCreateFunc = onCreateFunc ?? config.onCreateFunc;
            OnEnable = OnEnable ?? config.OnEnable;
            OnDisable = OnDisable ?? config.OnDisable;
            validateBeforeReturn = validateBeforeReturn ?? config.validateBeforeReturn;

            foreach (var tag in config.tags) {
                if (!tags.Contains(tag)) {
                    tags.Add(tag);
                }
            }
        }

        internal PoolConfig Clone() {
            var config = new PoolConfig(poolName) {
                prefab = prefab,
                initialSize = 0,
                maxSize = 0,
                autoExpand = false,
                resetTransformOnReturn = false,
                reparentOnReturn = false
            };

            config.UpdateConfig(this);
            return config;
        }
    }
}