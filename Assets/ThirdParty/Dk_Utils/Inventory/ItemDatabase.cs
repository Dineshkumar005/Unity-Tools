using Dk_Utils.ObjectPooling;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    [CreateAssetMenu(fileName = "Item Database", menuName = "Inventory/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [System.Serializable]
        public class RegistryItem
        {
            public Item item;

            [HideInInspector]
            public List<Item> instances = new List<Item>();
        }


        private static ItemDatabase _instance;
        private static ItemDatabase instance {
            get {
                if (_instance == null) {
                    _instance = Resources.Load<ItemDatabase>("Item Database/Item Database");
                    if (_instance == null) {
                        Debug.LogError("ItemRegistry not found. Please create an Item Database asset at Resources/Item Database.");
                    }
                }
                return _instance;
            }
        }


        [SerializeField]
        public List<RegistryItem> items = new List<RegistryItem>();
        public Dictionary<string, RegistryItem> itemDictionary = new Dictionary<string, RegistryItem>();

        public List<ItemCategory> itemCategories = new List<ItemCategory>();
        public List<ItemGroup> itemGroups = new List<ItemGroup>();


        public static Item GetItemByName(string itemName) {
            if (instance.itemDictionary.TryGetValue(itemName, out RegistryItem item)) {

                if (item.item.useUniqueInstance) {
                    foreach (var instanceItem in item.instances) {
                        if (instanceItem != null && instanceItem.active) {
                            instanceItem.active = true;
                            return instanceItem;
                        }
                    }
                }

                if(item.instances.Count <= 0) {
                    Item newItem = Instantiate(item.item);
                    item.instances.Add(newItem);

                    if(newItem.useUniqueInstance) {
                        newItem.active = true;
                    }

                    newItem.name = itemName;
                    return newItem;
                }

                return item.instances.First();
            }
            else {
                Debug.LogWarning("Item not found with name: " + itemName);
                return null;
            }
        }


        public static bool IsItemStackable(string itemName) {
            if (instance.itemDictionary.TryGetValue(itemName, out RegistryItem item)) {
                return item.item.isStackable;
            }
            else {
                Debug.LogWarning("Item not found with ID: " + itemName);
                return false;
            }
        }

        public static void AddPassiveItem(Item item) {
            item.active = false;
            return;
        }

        public void RefreshDictionary() {
            itemDictionary.Clear();

            for(int i = 0; i < items.Count; i++) {
                if (items[i] == null) {
                    items.RemoveAt(i);
                    i--;
                }

                if (!itemDictionary.ContainsKey(items[i].item.name)) {
                    items[i].item.active = false; // Ensure the item is not active by default
                    items[i].instances.Clear();
                    itemDictionary.Add(items[i].item.name, items[i]);
                }

            }
        }

        private void OnValidate() {
            RefreshDictionary();
        }
    }
}