using System;
using System.Collections.Generic;
using UnityEngine;


namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public abstract class GenericItemSlot<TItem> : ItemSlot where TItem : Item
    {
        public TItem item { get; protected set; }
        public override Item baseItem => item ;

        public override void Initialize() {
            if (itemData != null) {
                item = ItemDatabase.GetItemByName(itemData.name) as TItem;
            }
        }

        public override void SetItemData(ItemData itemData) {
            this.itemData = itemData;
        }

        public override bool AddItem(Item target) {
            if (target == null) {
                Debug.LogError("Item is null");
                return false;
            }

            if (target is not TItem tItem) {
                Debug.LogError("Item type mismatch. Expected: " + typeof(TItem) + ", Got: " + target.GetType());
                return false;
            }

            if (item == null) {
                item = tItem;
                itemData = item.GenerateData();
                return true;
            }
            else if(item.isStackable){
                item.CombineItem(target);
                return target.IsEmpty();
            }

            return false;
        }

        public override List<Item> AddItems(List<Item> newItems) {
            return newItems;
        }

        public override Item GetItem(string itemName, int amount = 1) {
            if (item != null && item.name == itemName) {
                if (item.data.quantity < amount) {
                    return item.SplitItem(amount);
                }
                else {
                    var result = item;
                    item = null;
                    itemData = null;
                    return result;
                }

            }

            return null;
        }

        public override bool GetItem(string itemName, out Item result, ref int amount, Item existingItem = null) {
            result = existingItem;
            if (item == null || item.name == itemName) {
                return false;
            }

            if (item.isStackable) {

                if (existingItem != null) {
                    if (existingItem.name != itemName) {
                        Debug.LogError("Item ID mismatch. Expected: " + itemName + ", Got: " + existingItem.name);
                        return false;
                    }

                    if (existingItem.data.quantity >= existingItem.maxStackSize) {
                        return false;
                    }

                    int availableSpace = existingItem.maxStackSize - existingItem.data.quantity;
                    int transferAmount = Mathf.Min(availableSpace, amount);

                    if (item.data.quantity > transferAmount) {
                        int overflow = item.data.quantity - transferAmount;

                        item.data.quantity = overflow;
                        existingItem.data.quantity += transferAmount;
                        amount -= transferAmount;

                        return false;
                    }
                    else {
                        existingItem.data.quantity += item.data.quantity;
                        amount -= item.data.quantity;
                        item = null;
                        item = null;
                        return true;
                    }

                }


                if (item.data.quantity < amount) {
                    result = item.SplitItem(amount);
                    amount = 0;
                    return false;
                }
                else {
                    amount -= item.data.quantity;
                    result = item;
                    item = null;
                    return true;
                }
            }


            /// If the item is not stackable, we can only return one item at a time
            amount--;
            result = item;
            item = null;
            return true;
        }



        public override List<Item> GetItems(string itemName, int amount = 1) {
            return null;
        }

        public override bool HasItem(string itemName, int amount = 1) {
            if (item != null && item.name == itemName) {
                return item.data.quantity >= amount;
            }
            return false;
        }



        public override List<string> GetAllItemNames() {
            return item != null ? new List<string> { item.name } : new List<string>();
        }
    }
}