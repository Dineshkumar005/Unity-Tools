using Dk_Utils.SaveSystem;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public class InventoryManager : MonoBehaviour, IMasterItemManager, ISaveable
    {
        [SerializeField] private Inventory inventory;
        public Inventory Inventory => inventory;


        private ObjectID objectID;
        public string UniqueID => objectID.UniqueID;

        private void Awake() {
            objectID = GetComponent<ObjectID>();

            if (inventory == null) {
                return;
            }
            inventory = inventory.Clone();
        }

        public bool AddItem(Item item) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return false;
            }
            return inventory.AddItem(item);
        }

        public List<Item> AddItems(List<Item> newItems) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.AddItems(newItems);
        }

        public GameObject DropItem(string itemName, int amount) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.DropItem(itemName, amount);
        }

        public GameObject DropItem(Item item) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.DropItem(item);
        }

        public void DropItems(List<Item> items) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return;
            }
            inventory.DropItems(items);
        }

        public List<string> GetAllItemNames() {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.GetAllItemNames();
        }

        public Item GetItem(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.GetItem(itemName, amount);
        }

        public List<Item> GetItems(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.GetItems(itemName, amount);
        }

        public bool HasItem(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return false;
            }
            return inventory.HasItem(itemName, amount);
        }

        public void Initialize() {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return;
            }
            inventory.Initialize();
        }

        public void SetInventory(Inventory inventory) {
            if (inventory == null) {
                Debug.LogError("Inventory is null.");
                return;
            }
            this.inventory = inventory;
            inventory.Initialize();
        }

        public virtual void UpdateData() {
            inventory.UpdateData();
        }

        public void PickUpItem(IItemManager source, string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return;
            }
            inventory.PickUpItem(source, itemName, amount);
        }

        public void PickUpItems(IItemManager source, List<Item> items) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return;
            }

            inventory.PickUpItems(source, items);
        }

        public Item GetItemById(int id, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }
            return inventory.GetItemById(id, amount);
        }

        public ItemSlotGroup GetItemSlotGroup(string slotGroupName) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set.");
                return null;
            }

            return inventory.GetItemSlotGroup(slotGroupName);
        }

        public object CaptureState() {
            inventory.UpdateData();
            return inventory;
        }

        public void RestoreState(object state) {
            if(state is Inventory inventory) {
                this.inventory = inventory;
                inventory.Initialize();
            }
        }
    }
}