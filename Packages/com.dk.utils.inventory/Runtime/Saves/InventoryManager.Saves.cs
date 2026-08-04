#if HAS_SAVE_SYSTEM

using Dk_Utils.Saves;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public partial class InventoryManager : ISaveable
    {
        public string UniqueID => objectID.ObjectName;

        public object CaptureState()
        {
            inventory.UpdateData();
            return inventory;
        }

        public void RestoreState(object state)
        {
            if (state is Inventory inventory)
            {
                this.inventory = inventory;
                inventory.Initialize();
            }
        }
    }
}

#endif