using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.Inventory {

    [System.Serializable]
    public abstract class ItemSlotGroup : IItemManager {
        public string name;

        public bool autoAddOrRemove = true;
        public abstract IReadOnlyList<ItemSlot> slots { get; }

        public virtual bool AddItem(Item item) {
            if (item == null) {
                Debug.LogError("Item is null");
                return false;
            }

            foreach (var slot in slots) {
                if (slot.AddItem(item)) {
                    return true;
                }
            }
            return false;
        }

        public virtual List<Item> AddItems(List<Item> newItems) {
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
                    foreach (var slot in slots) {
                        if (slot.item.name == item.name && slot.AddItem(item)) {
                            isAdded = true;
                            break;
                        }
                    }
                }
                else {
                    foreach (var slot in slots) {
                        if (slot.item == null) {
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

        public virtual List<string> GetAllItemNames() {
            List<string> itemNames = new List<string>();
            foreach (var slot in slots) {
                if (slot.item != null && !itemNames.Contains(slot.item.name)) {
                    itemNames.Add(slot.item.name);
                }
            }
            return itemNames;
        }

        public virtual Item GetItemById(int id, int amount = 1) {
            Item result = null;

            foreach (var slot in slots) {
                if (slot.IsEmpty()) {
                    continue;
                }

                var item = slot.GetItemById(id, amount);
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

        public virtual Item GetItem(string itemName, int amount = 1) {
            Item result = null;

            foreach(var slot in slots) {
                if (slot.IsEmpty()) {
                    continue;
                }

                var item = slot.GetItem(itemName, amount);
                if(item != null) {
                    if (!item.isStackable) {
                        return item;
                    }


                    if(result = null) {
                        result = item;
                    }
                    else {
                        result.CombineItem(item);
                    }

                    amount -= item.data.quantity;
                    if(amount <= 0) {
                        break;
                    }
                }
            }

            return result;
        }

        public virtual List<Item> GetItems(string itemName, int amount = 1) {
            List<Item> result = new List<Item>();

            foreach (var slot in slots) {
                var item = slot.GetItem(itemName, amount);
                if (item != null) {
                    result.Add(item);
                    amount -= item.data.quantity;

                    if (amount <= 0) {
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

                for (int j = i + 1; j < items.Count; j++) {
                    if (items[j].reachedMaxStack) {
                        continue;
                    }

                    if (items[i].CombineItem(items[j])) {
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

        public virtual bool HasItem(string itemName, int amount = 1) {
            bool isStackable = ItemDatabase.IsItemStackable(itemName);
            int totalAmount = 0;
            foreach (var slot in slots) {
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

        public virtual void Initialize() {
            foreach (var item in slots) {
                item.Initialize();
            }
        }

        public virtual void UpdateData() {
            foreach (var item in slots) {
                item.UpdateData();
            }
        }
    }
}
