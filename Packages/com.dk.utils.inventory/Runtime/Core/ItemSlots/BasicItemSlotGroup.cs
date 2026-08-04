using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory {

    [System.Serializable]
    public class BasicItemSlotGroup : ItemSlotGroup {

        [SerializeField]
        private List<BasicItemSlot> itemSlots = new List<BasicItemSlot>();

        public override IReadOnlyList<ItemSlot> slots => itemSlots;
    }
}
