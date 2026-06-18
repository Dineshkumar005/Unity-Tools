using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Newtonsoft.Json;
using System;
using Dk_Utils.Attributes;

namespace Dk_Utils.Inventory
{
    [CreateAssetMenu(fileName = "Inventory", menuName = "Inventory/Inventory")]
    public class Inventory : ScriptableObject, IMasterItemManager // , IResourceManager
    {
        [JsonIgnore]
        public Transform target;
        
        [SerializeReference, GenericList]
        public List<ItemSlotGroup> itemSlotGroups = new List<ItemSlotGroup>();

        public List<BasicItemSlot> itemSlots = new List<BasicItemSlot>();        
        
        public bool AddItem(Item item) {
            if (item == null) {
                Debug.LogError("Item is null");
                return false;
            }

            foreach (var group in itemSlotGroups) {
                if (!group.autoAddOrRemove) {
                    continue;
                }

                if (group.AddItem(item)) {
                    return true;
                }
            }

            foreach (var slot in itemSlots) {
                if (slot.AddItem(item)) {
                    return true;
                }
            }
            return false;
        }


        public List<Item> AddItems(List<Item> newItems) {
            if (newItems == null || newItems.Count == 0) {
                return newItems;
            }

            for(int i = 0; i < newItems.Count; i++) {
                if (AddItem(newItems[i])) {
                    newItems.RemoveAt(i);
                    i--;
                }
            }

            return newItems;
        }

        public List<string> GetAllItemNames() {
            List<string> itemNames = new List<string>();
            foreach (var slot in itemSlots) {
                if (slot.item != null && !itemNames.Contains(slot.item.name)) {
                    itemNames.Add(slot.item.name);
                }
            }

            foreach(var group in itemSlotGroups) {
                itemNames.AddRange(group.GetAllItemNames());
            }

            return itemNames;
        }

        public Item GetItemById(int id, int amount) {
            foreach(var group in itemSlotGroups) {
                var item = group.GetItemById(id, amount);
                if (item != null) return item;
            }

            foreach (var slot in itemSlots) {
                var item = slot.GetItemById(id);
                if (item != null) return item;
            }

            return null;
        }


        public Item GetItem(string itemName, int amount = 1) {
            Item result = null;

            foreach(var group in itemSlotGroups) {
                if (!group.autoAddOrRemove) {
                    continue;
                }

                var item = group.GetItem(itemName, amount);
                if (item != null) {
                    if(!item.isStackable) {
                        return item;
                    }
                    else {
                        if(result != null) {
                            result.CombineItem(item);
                        }
                        else {
                            result = item;
                        }
                    }

                    amount -= item.data.quantity;
                    if (amount <= 0) {
                        return result;
                    }
                }
            }

            foreach (var slot in itemSlots) {
                if (slot.IsEmpty()) {
                    continue;
                }

                var item = slot.GetItem(itemName, amount);
                if (item != null) {
                    if (!item.isStackable) {
                        return item;
                    }


                    if (result = null) {
                        result = item;
                    }
                    else {
                        result.CombineItem(item);
                    }

                    amount -= item.data.quantity;
                    if (amount <= 0) {
                        break;
                    }
                }
            }

            return result;
        }


        public List<Item> GetItems(string itemName, int amount = 1) {
            List<Item> result = new List<Item>();

            foreach (var group in itemSlotGroups) {
                if (!group.autoAddOrRemove) {
                    continue;
                }

                var items = group.GetItems(itemName, amount);
                foreach(var item in items) {
                    amount -= item.data.quantity;
                    result.Add(item);
                }

                if (amount <= 0) {
                    return GroupItems(result);
                }
            }

            foreach(var slot in itemSlots) {
                var item = slot.GetItem(itemName, amount);
                if(item != null) {
                    result.Add(item);
                    amount -= item.data.quantity;

                    if(amount <= 0) {
                        return GroupItems(result);
                    }
                }
            }

            return GroupItems(result);
        }

        private List<Item> GroupItems(List<Item> items) {
            for (int i = 0; i < items.Count - 1; i++) {
                if (items[i].reachedMaxStack) {
                    continue;
                }

                for (int j = i+1; j < items.Count; j++) {
                    if (items[j].reachedMaxStack) {
                        continue;
                    }

                    if (items[i].CombineItem(items[j])){
                        items.RemoveAt(j);
                        j--;
                    }

                    if (items[i].reachedMaxStack) {
                        break;
                    }
                }
            }

            return items;
        }

        public bool HasItem(string itemName, int amount = 1) {
            bool isStackable = ItemDatabase.IsItemStackable(itemName);
            int totalAmount = 0;

            foreach(var group in itemSlotGroups) {
                foreach (var slot in group.slots) {
                    if (slot.item == null || slot.item.name != itemName) {
                        continue;
                    }
                    if (isStackable) {
                        totalAmount += slot.item.data.quantity;
                    }
                    else {
                        totalAmount++;
                    }
                    if (totalAmount >= amount) {
                        return true;
                    }
                }
            }


            foreach (var slot in itemSlots) {
                if (slot.item == null || slot.item.name != itemName) {
                    continue;
                }
                if (isStackable) {
                    totalAmount += slot.item.data.quantity;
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
            foreach(var slotGroup in itemSlotGroups) {
                slotGroup.Initialize();
            }

            foreach (var item in itemSlots) {
                item.Initialize();
            }
        }

        public GameObject DropItem(string itemName, int amount) {
            if (ItemDatabase.IsItemDroppable(itemName)) {
                var items = GetItems(itemName, amount);
                if (items != null) {
                    GameObject go = null;
                    foreach (var item in items) {
                        go = item.Drop(target.position);
                    }
                    return go;
                }
                else {
                    return null;
                }
            }
            else {
                Debug.LogWarning($"Item {itemName} is not droppable.");
                return null;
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

                if(items[i].isEmpty) {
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
                if (!items[i].isEmpty) {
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

        public void PickUpItem(IItemManager source, string itemName, int amount = 1) {
            if (source == null) {
                return;
            }

            if (string.IsNullOrEmpty(itemName)) {
                Debug.LogError("Item name is null or empty");
                return;
            }

            var items = source.GetItems(itemName, amount);
            AddItems(items);
            source.AddItems(items);
        }

        public void PickUpItems(IItemManager source, List<Item> items) {
            if (source == null) {
                return;
            }

            foreach (var item in items) {
                if (item == null || item.isEmpty) {
                    continue;
                }

                var newItem = source.GetItemById(item.data.ID, item.data.quantity);
                if (!AddItem(newItem)) {
                    source.AddItem(newItem);
                }
            }
        }

        public virtual void UpdateData() {
            foreach (var item in itemSlots) {
                item.UpdateData();
            }
            foreach(var group in itemSlotGroups) {
                group.UpdateData();
            }
        }

        public Inventory Clone() {
            var inventory = Instantiate(this);
            inventory.UpdateData();
            inventory.Initialize();
            return inventory;
        }


        public ItemSlotGroup GetItemSlotGroup(string slotGroupName) {
            for (int i = 0; i < itemSlotGroups.Count; i++) {
                if (itemSlotGroups[i].name == slotGroupName) {
                    return itemSlotGroups[i];
                }
            }

            return null;
        }
    }
}