using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.Interactions;
using Dk_Utils.Attributes;
using Dk_Utils.ObjectPooling;
using System;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class ItemHolder : Interactable, IItemManager
    {   
        [ReadOnly]
        [Tooltip("All are set in runtime")]
        public BasicItemSlot itemSlot;

        private PooledObject pooledObject;

        #region item Manager

        public bool AddItem(Item item) {
            return itemSlot.AddItem(item);
        }

        public List<Item> AddItems(List<Item> newItems) {
            return itemSlot.AddItems(newItems);
        }

        public List<string> GetAllItemNames() {
            return itemSlot.GetAllItemNames();
        }

        public virtual Item GetItemById(int id, int amount) {
            return itemSlot.GetItemById(id, amount);
        }

        public Item GetItem(string itemName, int amount = 1) {
            return itemSlot.GetItem(itemName, amount);
        }

        public List<Item> GetItems(string itemName, int amount = 1) {
            return itemSlot.GetItems(itemName, amount);
        }

        public bool HasItem(string itemName, int amount = 1) {
            return itemSlot.HasItem(itemName, amount);
        }

        public void Initialize() {
            itemSlot.Initialize();
        }
        #endregion item manager

        private void Awake() {
            pooledObject = GetComponent<PooledObject>();
        }

        private void Start() {
            Initialize();
        }

        public override void Interact(InteractionEventArgs eventArgs) {
            if(itemSlot.slotItem == null) {
                return;
            }

            if(eventArgs.Interactor.TryGetComponent(out IMasterItemManager itemManager)) {
                //Item item = itemSlot.GetItem(itemSlot.item.name, itemSlot.item.data.quantity);
                //if (!itemManager.AddItem(item)){
                //    itemSlot.AddItem(item);
                //}
                itemManager.PickUpItem(this, itemSlot.item.name, itemSlot.item.data.quantity);
            }

            if(itemSlot.item == null && pooledObject) {
                pooledObject.Release();
            }
        }

        public virtual void UpdateData() {
            itemSlot.UpdateData();
        }
    }
}