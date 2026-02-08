using System;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    /// <summary>
    /// item is the base class for all items. It is used to create a item.
    /// <see cref="name"/> is used to identify the item. 
    /// It should be unique.
    /// <see cref="useUniqueInstance"/> is used to create a unique instance of the item.
    /// <seealso cref="IItemManager"/> should be accessed from the item manager.
    /// </summary>

    [Serializable]
    public class ItemData
    { 
        [HideInInspector] public string name;
        [HideInInspector] public Guid id { get; }
        public int referenceId;
        public int quantity = 1;
        [HideInInspector] public bool useUniqueInstance;

        public ItemData() {
            id = Guid.NewGuid();
        }
    }
}