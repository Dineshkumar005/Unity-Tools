using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public class InventoryManager : MonoBehaviour, IMasterItemManager
    {
        [SerializeField] private Inventory inventory;
        public Inventory Inventory => inventory;
        
        private Dictionary<IItemManager, GameObject> itemManagers = new Dictionary<IItemManager, GameObject>();

        private float lastUpdateTime = 0f;
        private const float updateInterval = 0.1f;

        private void Start() {
            if (inventory == null) {
                return;
            }
            inventory.Initialize();
        }

        public bool AddItem(Item item) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return false;
            }
            return inventory.AddItem(item);
        }

        public List<Item> AddItems(List<Item> newItems) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return null;
            }
            return inventory.AddItems(newItems);
        }

        public GameObject DropItem(Item item) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return null;
            }
            return inventory.DropItem(item);
        }

        public void DropItems(List<Item> items) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return;
            }
            inventory.DropItems(items);
        }

        public List<string> GetAllItemNames() {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return null;
            }
            return inventory.GetAllItemNames();
        }

        public Item GetItem(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return null;
            }
            return inventory.GetItem(itemName, amount);
        }

        public List<Item> GetItems(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return null;
            }
            return inventory.GetItems(itemName, amount);
        }

        public bool HasItem(string itemName, int amount = 1) {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return false;
            }
            return inventory.HasItem(itemName, amount);
        }

        public void Initialize() {
            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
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

        private void OnTriggerEnter(Collider other) {
            if(other.TryGetComponent(out IItemManager itemManager)) {
                itemManagers[itemManager] = other.gameObject;
                TrySetAsActiveSource(itemManager);
            }
        }

        public void TrySetAsActiveSource(IItemManager itemManager) {
            if(itemManager == null) {
                Debug.LogError("ItemManager is null.");
                return;
            }

            if (inventory == null) {
                Debug.LogError("Inventory is not set in the InventoryManager.");
                return;
            }

            if (inventory.activeSource == null || inventory.activeSource != itemManager) {
                inventory.activeSource = itemManager;
            }

            float currentActiveDistance = Vector3.Distance(itemManagers[inventory.activeSource].transform.position, transform.position);
            float newItemManagerDistance = Vector3.Distance(itemManagers[itemManager].transform.position, transform.position);

            if (newItemManagerDistance < currentActiveDistance) {
                inventory.activeSource = itemManager;
            }
        }

        public void RemoveItemManager(IItemManager itemManager) {
            if (itemManagers.ContainsKey(itemManager)) {
                itemManagers.Remove(itemManager);
            }
            if (inventory.activeSource == itemManager) {
                inventory.activeSource = null;

                if( itemManagers.Count == 0) {
                    inventory.activeSource = null;
                    return;
                }

                float closestDistance = float.MaxValue;
                IItemManager closestItemManager = null;

                foreach (var kvp in itemManagers) {
                    float distance = Vector3.Distance(kvp.Value.transform.position, transform.position);
                    if (distance < closestDistance) {
                        closestDistance = distance;
                        closestItemManager = kvp.Key;
                    }
                }

                if (closestItemManager != null) {
                    inventory.activeSource = closestItemManager;
                }
            }
        }

        private void OnTriggerStay(Collider other) {
            if (Time.time - lastUpdateTime > updateInterval) {
                lastUpdateTime = Time.time;
                if (other.TryGetComponent(out IItemManager itemManager)) {
                    TrySetAsActiveSource(itemManager);
                }
            }
        }
    }
}