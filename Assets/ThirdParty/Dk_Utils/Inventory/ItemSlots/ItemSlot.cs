using UnityEngine;
using System.Collections.Generic;
using Unity.Plastic.Newtonsoft.Json;
using System;
using Dk_Utils.EditorTools;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public abstract class ItemSlot : IItemManager
    {
        [JsonProperty]
        [SerializeReference] protected ItemData itemData;

        [JsonIgnore]
        public abstract Item baseItem { get; }

        protected ItemSlot() {
            itemData = new();
        }


        public abstract void Initialize();

        public abstract bool AddItem(Item item);
        public abstract List<Item> AddItems(List<Item> newItems);

        public abstract bool GetItem(string itemName, out Item result, ref int amount, Item existingItem = null);
        public abstract Item GetItem(string itemName, int amount = 1);
        public abstract List<Item> GetItems(string itemName, int amount = 1);
        
        public abstract bool HasItem(string itemName, int amount = 1);

        public abstract void SetItemData(ItemData itemData);

        public abstract List<string> GetAllItemNames();
    }
}