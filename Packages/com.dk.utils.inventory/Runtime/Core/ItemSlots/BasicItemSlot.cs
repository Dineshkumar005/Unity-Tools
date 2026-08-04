using Newtonsoft.Json;
using System;
using UnityEngine;

namespace Dk_Utils.Inventory {
    [System.Serializable]
    public class BasicItemSlot : ItemSlot {
        [JsonIgnore]
        [SerializeReference]
        internal Item slotItem;

        public override Item item {
            get => slotItem;
            protected set {
                slotItem = value;
            }
        }

        public override Type GetSupportedItemType() {
            return typeof(Item);
        }
    }
}
