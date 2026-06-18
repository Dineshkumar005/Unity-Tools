using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json;
using System;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public abstract class ItemSlot : IItemManager
    {
        [JsonProperty]
        [SerializeReference] protected ItemData itemData;

        public event Action OnChange;

        [JsonIgnore]
        public abstract Item item { get; protected set; }

        public virtual void Initialize() {
            if(itemData == null) {
                item = null;
                return;
            }

            item = ItemDatabase.GetItemByID(itemData.itemID);
            if (item == null) {
                itemData = null;
                return;
            }

            item.Initialize(ItemDataFactory.CloneData(itemData));
            itemData = item.data;
            item.OnChanged += OnItemChange;

            RaiseChangeEvent();
        }

        public virtual void SetItemData(ItemData itemData) {
            this.itemData = itemData;
            Initialize();
        }

        protected void RaiseChangeEvent() {
            OnChange?.Invoke();
        }


        public virtual bool AddItem(Item target) {
            if (target == null) {
                Debug.LogError("Item is null");
                return false;
            }

            if (IsFull() || !CanAddItem(target)) {
                return false;
            }

            if (item == null) {
                item = target;
                item.OnChanged += OnItemChange;

                RaiseChangeEvent();
                return true;
            }
            else {
                item.CombineItem(target);

                RaiseChangeEvent();
                return target.isEmpty;
            }
        }

        public bool IsFull() {
            if (item == null) {
                return false;
            }

            return item.reachedMaxStack;
        }

        public bool IsEmpty() {
            return item == null;
        }

        public virtual List<Item> AddItems(List<Item> newItems) {
            bool added = false;

            for (int i = 0; i < newItems.Count; i++) {
                Item item = newItems[i];
                if (AddItem(item)) {
                    added = true;
                    newItems.RemoveAt(i);
                    i--;
                }

                if(IsFull()) {
                    break;
                }
            }

            if (added) {
                RaiseChangeEvent();
            }

            return newItems;
        }

        public virtual Item GetItemById(int id, int amount = 1) {
            if (item == null || item.data.ID != id) {
                return GetItem(item.name, amount);
            }
            return null;
        }

        public virtual Item GetItem(string itemName, int amount = 1) {
            if (item != null && item.name == itemName) {
                if (amount == -1 || item.data.quantity <= amount) {
                    var result = item;
                    
                    item.OnChanged -= OnItemChange;
                    item = null;

                    RaiseChangeEvent();
                    return result;
                }
                else {
                    var result = item.SplitItem(amount);
                    RaiseChangeEvent();

                    result.OnChanged -= OnItemChange;
                    return result;
                }
            }

            return null;
        }

        public virtual List<Item> GetItems(string itemName, int amount = 1) {
            return new List<Item>() { GetItem(itemName, amount) };
        }
        
        public virtual bool HasItem(string itemName, int amount = 1) {
            if (item != null && item.name == itemName) {
                return item.data.quantity >= amount;
            }
            return false;
        }


        public virtual List<string> GetAllItemNames() {
            var result = new List<string>();
            if (item != null) {
                result.Add(item.name);
            }

            return result;
        }


        protected virtual bool CanAddItem(Item item) {
            return true;
        }

        public abstract Type GetSupportedItemType();

        public virtual void UpdateData() {
            itemData = item?.GenerateData();
        }

        protected virtual void OnItemChange(Item item) {
            if(this.item == item) {
                if(item.data.quantity <= 0) {
                    this.item = null;
                }
            }

            OnChange?.Invoke();
        }
    }
}