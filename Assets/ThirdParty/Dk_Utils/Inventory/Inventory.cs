using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.Inventory.Items;
using System.Linq;
using UnityEngine.UIElements;
using Unity.Plastic.Newtonsoft.Json;

namespace Dk_Utils.Inventory
{
    [CreateAssetMenu(fileName = "Inventory", menuName = "Inventory/Inventory")]
    public class Inventory : ScriptableObject, IMasterItemManager, IResourceManager
    {
        [JsonIgnore]
        public Transform target;
        public List<BasicItemSlot> generalItemSlots = new List<BasicItemSlot>();
        public List<IItemManager> sources = new List<IItemManager>();
        public IItemManager activeSource;

        public int Add(string resourceName, int amount) {
            //foreach (var resource in resources) {
            //    if (resource.baseItem.name == resourceName) {
            //        return resource.baseItem.Add(resourceName, amount);
            //    }
            //}
            return amount;
        }

        public int Get(string resourceName, int amount) {
            //foreach (var resource in resources) {
            //    if (resource.baseItem.name == resourceName) {
            //        return resource.baseItem.Get(resourceName, amount);
            //    }
            //}
            return 0;
        }


        public bool Has(string resourceName, int amount = 1) {
            //int totalAmount = 0;
            //foreach (var resource in resources) {
            //    if (resource.baseItem.name == resourceName) {
            //        ResourceItem.ResourceItemData resourceData = resource.baseItem.data as ResourceItem.ResourceItemData;
            //        totalAmount += resourceData.currentAmount;
            //        if (totalAmount >= amount) {
            //            return true;
            //        }
            //    }
            //}
            return false;
        }

        public bool AddItem(Item item) {
            if (item == null) {
                Debug.LogError("Item is null");
                return false;
            }
            if (item.isStackable) {
                foreach (var slot in generalItemSlots) {
                    if (slot.baseItem.name == item.name && slot.AddItem(item)) {
                        return true;
                    }
                }
            }
            foreach (var slot in generalItemSlots) {
                if (slot.baseItem == null) {
                    return slot.AddItem(item);
                }
            }
            return false;
        }


        public List<Item> AddItems(List<Item> newItems) {
            if (newItems == null || newItems.Count == 0) {
                return newItems;
            }

            HashSet<string> overflowItems = new HashSet<string>();

            foreach (Item item in newItems.ToList()) {
                if (item == null) {
                    Debug.LogError("Item is null");
                    continue;
                }

                if (overflowItems.Contains(item.name)) {
                    continue;
                }

                bool isAdded = false;

                if (item.isStackable) {
                    foreach (var slot in generalItemSlots) {
                        if (slot.baseItem.name == item.name && slot.AddItem(item)) {
                            isAdded = true;
                            break;
                        }
                    }
                }
                else {
                    foreach (var slot in generalItemSlots) {
                        if (slot.baseItem == null) {
                            if (slot.AddItem(item)) {
                                isAdded = true;
                                break;
                            }
                        }
                    }

                }

                if (isAdded) {
                    newItems.Remove(item);
                }
                else {
                    overflowItems.Add(item.name);
                }
            }
            return newItems;
        }

        public List<string> GetAllItemNames() {
            List<string> itemNames = new List<string>();
            foreach (var slot in generalItemSlots) {
                if (slot.baseItem != null && !itemNames.Contains(slot.baseItem.name)) {
                    itemNames.Add(slot.baseItem.name);
                }
            }
            return itemNames;
        }

        public Item GetItem(string itemName, int amount = 1) {
            Item result = null;
            bool isStackable = ItemDatabase.IsItemStackable(itemName);

            foreach (var slot in generalItemSlots) {
                if (slot.baseItem == null || slot.baseItem.name != itemName) {
                    continue;
                }

                if (isStackable) {
                    slot.GetItem(itemName, out result, ref amount, result);

                    if (result != null && (result.data.quantity >= amount || result.data.quantity == result.maxStackSize)) {
                        return result;
                    }
                }
                else {
                    return slot.GetItem(itemName);
                }
            }

            return result;
        }


        public List<Item> GetItems(string itemName, int amount = 1) {

            if (ItemDatabase.IsItemStackable(itemName)) {

                HashSet<Item> result = new HashSet<Item>();
                Item retrievedItem = null;

                for (int i = 0; i < generalItemSlots.Count; i++) {
                    if (generalItemSlots[i].baseItem == null || generalItemSlots[i].baseItem.name != itemName) {
                        continue;
                    }
                    bool repeat = !generalItemSlots[i].GetItem(itemName, out retrievedItem, ref amount, retrievedItem);
                    if (retrievedItem == null) {
                        Debug.LogError("Item is null");
                        continue;
                    }

                    result.Add(retrievedItem);

                    if (retrievedItem.data.quantity == retrievedItem.maxStackSize) {
                        retrievedItem = null;
                    }

                    if (amount <= 0) {
                        return new List<Item>(result);
                    }

                    if (repeat) {
                        i--;
                    }
                }
            }
            else {
                List<Item> result = new List<Item>();
                foreach (var slot in generalItemSlots) {
                    if (slot.baseItem == null || slot.baseItem.name != itemName) {
                        continue;
                    }

                    result.Add(slot.GetItem(itemName));
                    if (result.Count >= amount) {
                        return result;
                    }
                }

                return result;
            }

            return null;
        }

        public bool HasItem(string itemName, int amount = 1) {
            bool isStackable = ItemDatabase.IsItemStackable(itemName);
            int totalAmount = 0;
            foreach (var slot in generalItemSlots) {
                if (slot.baseItem == null || slot.baseItem.name != itemName) {
                    continue;
                }
                if (isStackable) {
                    totalAmount += slot.baseItem.data.quantity;
                }
                else {
                    totalAmount++;
                }
                if (totalAmount >= amount) {
                    return true;
                }
            }
            return false;
        }

        public void Initialize() {
            foreach (var item in generalItemSlots) {
                item.Initialize();
            }
        }


        public GameObject DropItem(Item item) {
            if (item == null) {
                Debug.LogError("Item is null");
                return null;
            }
            if (!item.isDroppable) {
                Debug.LogWarning($"Item {item.name} is not droppable.");
                return null;
            }
            
            return item.Drop(target.position);
        }

        public void DropItems(List<Item> items) {
            Dictionary<string, List<Item>> itemsByName = new Dictionary<string, List<Item>>();

            for (int i = 0; i < items.Count; i++) {
                if (items[i] == null) {
                    Debug.LogError("Item is null");
                    continue;
                }

                if(items[i].IsEmpty()) {
                    Debug.LogWarning($"Item {items[i].name} is empty and will be skipped.");
                    continue;
                }

                if (!items[i].isDroppable) {
                    continue;
                }


                if (!itemsByName.ContainsKey(items[i].name)) {
                    itemsByName[items[i].name] = new List<Item>();
                }
                if (ItemDatabase.IsItemStackable(items[i].name)) {

                    for (int j = 0; j < itemsByName[items[i].name].Count; j++) {
                        if (items[i].maxStackSize <= itemsByName[items[i].name][j].data.quantity) {
                            continue;
                        }
                        itemsByName[items[i].name][j].CombineItem(items[i]);
                    }
                }
                if (!items[i].IsEmpty()) {
                    itemsByName[items[i].name].Add(items[i]);
                }

                items.RemoveAt(i);
                i--;
            }
            foreach (var itemGroup in itemsByName) {
                if (itemGroup.Value.Count == 0) {
                    continue;
                }
                Item item = itemGroup.Value[0];
                GameObject droppedItem = item.Drop(target.position);
            }
        }

        public Item PickUpItem(string itemName, int amount = 1) {
            if (string.IsNullOrEmpty(itemName)) {
                Debug.LogError("Item name is null or empty");
                return null;
            }

            return activeSource?.GetItem(itemName, amount);

        }
    }
}