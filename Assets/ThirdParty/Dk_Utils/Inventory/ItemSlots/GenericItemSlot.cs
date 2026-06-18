using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class GenericItemSlot<TItem> : ItemSlot where TItem : Item
    {
        [JsonIgnore]
        [SerializeReference]
        internal TItem slotItem;

        public override Item item {
            get => slotItem;
            protected set {
                if(value is TItem || value == null) {
                    slotItem = (TItem)value;
                }
            }
        }

        protected override bool CanAddItem(Item item) {
            return item is TItem;
        }


        public override Type GetSupportedItemType() {
            return typeof(TItem);
        }
    }
}