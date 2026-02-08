using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.UnityTools;
using Unity.Properties;
using Dk_Utils.ObjectPooling;

namespace Dk_Utils.Inventory
{
    /// <summary>
    /// Item is the base class for all items.
    /// If you want use custom ItemData you can create a new class that inherits from ItemData and override the GenerateData method.
    /// </summary>
    public abstract class Item : ScriptableObject
    {
        [Tooltip("The name of the item. This is used for the item ID and should be unique.")]
        public ItemCategory category;
        public string description;
        public Sprite icon;
        public bool useUniqueInstance; 
        public int groupID;
        public int maxStackSize = 1;
        public GameObject prefab;


        // for registry
        public bool active { get; internal set; } = false;


        public bool isDroppable = false;
        public GameObject dropPrefab;
        private GameObject dropInstance;
        public List<ComponentAction> dropActions = new List<ComponentAction>();

        [HideInInspector] public bool isStackable;

        [SerializeReference]
        public ItemData data = null;

        public bool IsEmpty() {
            if (data == null) {
                return true;
            }
            else {
                return data.quantity <= 0;
            }
        }


        public virtual Item SplitItem(int amount) {
            if (amount <= 0 || amount > data.quantity) {
                Debug.LogError("Invalid amount to split: " + amount);
                return null;
            }

            Item newItem = ItemDatabase.GetItemByName(name);
            if (newItem == null) {
                Debug.LogError("Failed to create new item for splitting. Item name: " + name);
                return null;
            }

            newItem.data.quantity = amount;
            data.quantity -= amount;
            if (data.quantity <= 0) {
                data.quantity = 0;
            }

            if (data.quantity == 0) {
                ItemDatabase.AddPassiveItem(this);
            }

            return newItem;
        }


        /// <summary>
        /// This method is used to merge items. It will check if the item can be merged with the current item.
        /// </summary>
        /// <param name="item"></param>
        /// <returns> True if the item was merged successfully, false if the item was not merged.</returns>
        public virtual bool CombineItem(Item item) {
            if (item == null) {
                Debug.LogError("Item is null");
                return false;
            }

            if (!item.isStackable) {
                Debug.LogError("Item is not stackable");
                return false;
            }

            int totalQuantity = data.quantity + item.data.quantity;
            if (totalQuantity > maxStackSize) {
                int overflow = totalQuantity - maxStackSize;
                data.quantity = overflow;
                item.data.quantity = maxStackSize;
                return false;
            }
            else {
                data.quantity = 0;
                data.quantity = totalQuantity;

                ItemDatabase.AddPassiveItem(item);
                return true;
            }
        }

        public virtual Item Clone() {
            return Instantiate(this);
        }

        public virtual GameObject Drop(Vector3 position) {
            GameObject dropPrefabToUse = dropPrefab != null ? dropPrefab : prefab;
            if (dropPrefabToUse == null) {
                Debug.LogError("Drop prefab is null for item: " + name);
                return null;
            }
            if (dropInstance == null) {
                dropInstance = ObjectPool.GetOrCreateObjectPool(this, name, dropPrefabToUse);
                if (dropInstance == null) {
                    Debug.LogError("Failed to create drop instance for item: " + name);
                    return null;
                }
                dropInstance.transform.SetParent(null);
                dropInstance.transform.position = position;
                dropInstance.transform.rotation = Quaternion.identity;
            }
            else {
                dropInstance.transform.position = position;
            }
            dropInstance.GetComponent<ItemHolder>().AddItem(this);
            return dropInstance;
        }

        public virtual ItemData GenerateData() {
            var data = new ItemData();
            UpdateData(data);
            return data;
        }

        protected virtual void UpdateData(ItemData data) {
            data.name = name;
            data.useUniqueInstance = useUniqueInstance;
        }

        public T GetData<T>() where T : ItemData {
            if (data is T tData) {
                return tData;
            }
            else {
                Debug.LogError("Item data is not of type " + typeof(T));
                return null;
            }
        }
    }
}