using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.ObjectPooling;
using Dk_Utils.Attributes;
using System;
using Dk_Utils.Tools.ComponentActions;

namespace Dk_Utils.Inventory
{
    /// <summary>
    /// Item is the base class for all items.
    /// If you want use custom ItemData you can create a new class that inherits from ItemData and override the GenerateData method.
    /// </summary>
    public class Item : ScriptableObject
    {
        [field: SerializeField, ReadOnly]
        public int ID { get; internal set; } = Guid.NewGuid().GetHashCode();

        public int categoryID;

        [TextArea]
        public string description;
        public Sprite icon;
        [Space]
        public int maxStackSize = 1;
        public GameObject prefab;

        public bool isDroppable = false;
        public GameObject dropPrefab;
        public List<ComponentAction> dropActions = new List<ComponentAction>();

        public bool isStackable {
            get { return maxStackSize > 1 || maxStackSize < 0; }
        }

        [SerializeReference]
        public ItemData data = null;

        public event Action<Item> OnChanged;

        public bool isEmpty {
            get => data == null || data.quantity <= 0;
        }

        public bool reachedMaxStack {
            get => data != null && data.quantity == maxStackSize;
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
                ItemDatabase.ReturnItem(this);
            }

            RaiseOnChangeEvent();
            return newItem;
        }


        /// <summary>
        /// This method is used to merge items. It will check if the item can be merged with the current item.
        /// </summary>
        /// <param name="item"></param>
        /// <returns> True if the item was merged successfully, false if the item was not merged.</returns>
        public virtual bool CombineItem(Item item) {
            if (item == null) {
                return false;
            }

            if(ID != item.ID) {
                return false;
            }

            if (!item.isStackable) {
                return false;
            }

            if(maxStackSize < 0) {
                data.quantity += item.data.quantity;
                item.data.quantity = 0;
                ItemDatabase.ReturnItem(item);

                RaiseOnChangeEvent();
                return true;
            }

            int totalQuantity = data.quantity + item.data.quantity;
            if (totalQuantity > maxStackSize) {
                int overflow = totalQuantity - maxStackSize;
                data.quantity = maxStackSize;
                item.data.quantity = overflow;

                RaiseOnChangeEvent();
                item.RaiseOnChangeEvent();
                return false;
            }
            else {
                data.quantity = 0;
                data.quantity = totalQuantity;

                ItemDatabase.ReturnItem(item);

                RaiseOnChangeEvent();
                item.RaiseOnChangeEvent();
                return true;
            }
        }

        public virtual Item Clone() {
            var instance = Instantiate(this);
            instance.data = data == null ? null : GenerateData();
            instance.name = name;
            return instance;
        }

        public virtual GameObject Drop(Vector3 position) {
            GameObject dropPrefabToUse = dropPrefab != null ? dropPrefab : prefab;
            if (dropPrefabToUse == null) {
                Debug.LogError("Drop prefab is null for item: " + name);
                return null;
            }

            string poolName = $"{GetType().Name}_{dropPrefabToUse.name}";
            var dropInstance = ObjectPool.GetPooledObject(poolName, true);
            if (dropInstance == null) {
                Debug.LogError("Failed to create drop instance for item: " + name);
                return null;
            }
            dropInstance.transform.SetParent(null);
            dropInstance.transform.position = position;
            dropInstance.transform.rotation = Quaternion.identity;

            RaiseOnChangeEvent();
            dropInstance.GetComponent<ItemHolder>().AddItem(this);
            return dropInstance;
        }

        public virtual ItemData GenerateData() {
            var generatedData = CreateDataContainer();
            ItemDataFactory.CopyData(data, generatedData);
            return generatedData;
        }

        // empty data
        public virtual ItemData CreateDataContainer() {
            return new ItemData(ID);
        }

        public virtual void Initialize(ItemData newData) {
            data = newData ?? ItemDatabase.GetDefaultData(ID);
        }


        public virtual void UpdateData() { }

        public T GetData<T>() where T : ItemData {
            if (data is T tData) {
                return tData;
            }
            else {
                Debug.LogError("Item data is not of type " + typeof(T));
                return null;
            }
        }

        protected virtual void RaiseOnChangeEvent() {
            OnChanged?.Invoke(this);
        }

        public virtual void Reset() {
#if UNITY_EDITOR
            if (!Application.isPlaying) {
                return;
            }
#endif
            data = ItemDatabase.GetDefaultData(ID);
            OnChanged = null;
        }

        [ContextMenu("Reset Data")]
        public virtual void ResetData() {
            data = CreateDataContainer();
            Debug.Log(data.itemID);
        }


        private void OnValidate() {
            data = data ?? CreateDataContainer();
        }
    }
}