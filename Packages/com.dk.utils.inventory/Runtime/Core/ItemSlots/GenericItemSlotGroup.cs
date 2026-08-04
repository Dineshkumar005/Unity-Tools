using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory {

    [System.Serializable]
    public class GenericItemSlotGroup<TItemType> : ItemSlotGroup where TItemType : Item {

        [SerializeField]
        private List<GenericItemSlot<TItemType>> itemSlots = new();

        public override IReadOnlyList<ItemSlot> slots => itemSlots;
    }
}
