using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.ObjectPooling;


#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Dk_Utils.Inventory
{
    [CreateAssetMenu(fileName = "Item Database", menuName = "Inventory/Item Database")]
    public partial class ItemDatabase : ScriptableObject
    {
        [System.Serializable]
        public class RegistryItem
        {
            [SerializeField] internal int id = 0;
#if UNITY_EDITOR
            [SerializeField] internal string itemTypeName;
#endif
            public Item item;

            private Stack<Item> freeInstances;
            private HashSet<Item> usedInstances;


            public void Initialize(PoolConfig poolConfig) {
                item.ID = id;

                freeInstances = new();
                usedInstances = new();

                CreatePool(item.prefab, poolConfig);
                CreatePool(item.dropPrefab, poolConfig);
            }

            private void CreatePool(GameObject obj, PoolConfig config) {
                if (obj == null) {
                    return;
                }

                var pooledObj = obj.GetComponent<PooledObject>();
                if (pooledObj == null) {
                    return;
                }

                config.poolName = $"{item.name}_{obj.name}";
                config.prefab = pooledObj;
                ObjectPool.CreateObjectPool(item, config);
            }

            public Item GetInstance() {
                if (freeInstances.Count > 0) {
                    var instance = freeInstances.Pop();
                    usedInstances.Add(instance);
                    instance.Reset();
                    return instance;
                }

                var newItem = item.Clone();
                usedInstances.Add(newItem);
                return newItem;
            }

            internal void ClearInstances() {
                /*
                // no need to destroy
                for(int i = instances.Count -1; i>=0; i--) {
                    if (instances[i] != null) {
                        DestroyImmediate(instances[i], true);
                    }
                }
                */
                freeInstances?.Clear();
                usedInstances?.Clear();
            }

            public void Return(Item item) {
                if (usedInstances.Remove(item)) {
                    freeInstances.Push(item);
                }
            }

            public ItemData GetDefaultData() {
                return item.GenerateData();
            }
        }


        private static ItemDatabase _instance;
        private static ItemDatabase instance {
            get {
                if (_instance == null) {
                    Initialize();
                }
                return _instance;
            }
        }

        [OnCodeInitializing]
        private static void Initialize() {
            _instance = Instantiate(Resources.Load<ItemDatabase>("Item Database/Item Database"));
            if (_instance == null) {
                Debug.LogError("ItemRegistry not found. Please create an Item Database asset at Resources/Item Database.");
            }

            _instance.BuildDictionary();
        }


        [SerializeField]
        internal List<RegistryItem> items = new List<RegistryItem>();
        internal Dictionary<int, RegistryItem> itemDictionary;
        internal Dictionary<string, int> nameToIdMap;

        public List<ItemCategory> itemCategories = new List<ItemCategory>();
        public List<ItemGroup> itemGroups = new List<ItemGroup>();

        public PoolConfig poolConfig = new PoolConfig {
            autoExpand = true,
            //isPersistent = true,
            dontDestroyOnLoad = true,
            initialSize = 5,
            resetTransformOnReturn = true,
        };

        public static Item GetItemByName(string itemName) {
            if(GetItemIdByName(itemName, out var id) && instance.itemDictionary.TryGetValue(id, out RegistryItem item)) {
                return item.GetInstance();
            }
            return null;
        }

        public static Item GetItemByID(int itemId) {
            if (instance.itemDictionary.TryGetValue(itemId, out RegistryItem item)) {
                return item.GetInstance();
            }
            else {
                Debug.LogWarning("Item not found with ID: " + itemId);
                return null;
            }
        }


        public static bool IsItemStackable(string itemName) {
            if (GetItemIdByName(itemName, out var id) && instance.itemDictionary.TryGetValue(id, out RegistryItem item)) {
                return item.item.isStackable;
            }
            else {
                Debug.LogWarning("Item not found with ID: " + itemName);
                return false;
            }
        }

        public static bool IsItemDroppable(string itemName) {
            if (GetItemIdByName(itemName, out var id) && instance.itemDictionary.TryGetValue(id, out RegistryItem item)) {
                return item.item.isDroppable;
            }

            return false;
        }

        public static void ReturnItem(Item item) {
            if (instance.itemDictionary.TryGetValue(item.ID, out RegistryItem registryItem)) {
                registryItem.Return(item);
            }
            else {
                Debug.LogWarning("Item not found with ID: " + item.name);
            }
        }

        public void BuildDictionary() {
            itemDictionary = new Dictionary<int, RegistryItem>();
            nameToIdMap = new Dictionary<string, int>();

            for(int i = 0; i < items.Count; i++) {
                if (items[i] == null) {
                    items.RemoveAt(i);
                    i--;
                }

                if (!itemDictionary.ContainsKey(items[i].id)) {

                    itemDictionary.Add(items[i].id, items[i]);
                    nameToIdMap.Add(items[i].item.name, items[i].id);

                    items[i].Initialize(poolConfig);
                }
            }
        }

        private void OnDisable() {
            if(itemDictionary == null) {
                return;
            }

            foreach(var itemKV in itemDictionary) {
                itemKV.Value.ClearInstances();
            }

            itemDictionary = null;
        }

        public static ItemData GetDefaultData(int itemId) {
            if (instance.itemDictionary.TryGetValue(itemId, out RegistryItem item)) {
                return item.GetDefaultData();
            }
            else {
                Debug.LogWarning("Item not found with ID: " + itemId);
                return null;
            }
        }

        public static string GetItemNameById(int itemId) {
            if (instance.itemDictionary.TryGetValue(itemId, out RegistryItem registryItem)) {
                return registryItem.item.name;
            }
            else {
                Debug.LogWarning("Item not found with ID: " + itemId);
                return null;
            }
        }

        public static bool GetItemIdByName(string itemName, out int id) {
            if (instance.nameToIdMap.TryGetValue(itemName, out  id)) {
                return true;
            }

            Debug.LogWarning("Item not found with Name: " + itemName);
            return false;
        }


        public static ItemCategory GetCategory(int categoryId) {
            foreach (var category in instance.itemCategories) {
                if (category.ID == categoryId) {
                    return category;
                }
            }
            return null;
        }
    }
}