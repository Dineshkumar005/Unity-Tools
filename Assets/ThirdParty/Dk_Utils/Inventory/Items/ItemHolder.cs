using System.Collections.Generic;
using UnityEngine;
using Dk_Utils.Interactions;
using Dk_Utils.EditorTools;
using Dk_Utils.ObjectPooling;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class ItemHolder : Interactable, IItemManager
    {
        [ReadOnly]
        [Tooltip("All are set in runtime")]
        public BasicItemSlot itemSlot;

        #region item Manager

        public bool AddItem(Item item) {
            if (itemSlot.AddItem(item)) {
                itemSlot.SetItemData(item.GenerateData());
            }
            return false;
        }

        public List<Item> AddItems(List<Item> newItems) {
            return newItems;
        }

        public List<string> GetAllItemNames() {
            return null;
        }


        public Item GetItem(string itemName, int amount = 1) {
            return itemSlot.GetItem(itemName, amount);
        }

        public List<Item> GetItems(string itemName, int amount = 1) {
            return null;
        }

        public bool HasItem(string itemName, int amount = 1) {
            return itemSlot.HasItem(itemName, amount);
        }

        public void Initialize() {
            itemSlot.Initialize();
        }
        #endregion item manager

        private void Awake() {
            Initialize();
        }

        public override void Interact(InteractionEventArgs eventArgs) {
            if(itemSlot.item == null) {
                return;
            }

            if(eventArgs.Interactor.TryGetComponent(out IItemManager itemManager)) {
                Item item = itemSlot.GetItem(itemSlot.baseItem.name);
                if (!itemManager.AddItem(item)){
                    itemSlot.AddItem(item);
                }
                if(itemSlot.baseItem == null) {
                    PooledObject pooledObject = GetComponent<PooledObject>();
                    pooledObject.Release();
                }
            }
        }
    }
}