using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Dk_Utils.Inventory
{
    /// <summary>
    /// item is the base class for all items. It is used to create a item.
    /// <see cref="name"/> is used to identify the item. 
    /// It should be unique.
    /// <see cref="useUniqueInstance"/> is used to create a unique instance of the item.
    /// <seealso cref="IItemManager"/> should be accessed from the item manager.
    /// </summary>

    [MovedFrom("Dk_Utils")]
    [Serializable, GeneratePropertyBag]
    public class ItemData
    {
        [DontCreateProperty]
        [HideInInspector] public readonly int ID;
        [HideInInspector] public int itemID;
        [HideInInspector] public int quantity = 1;
        //[HideInInspector] public bool useUniqueInstance;

        public ItemData(int itemID) {
            ID = Guid.NewGuid().GetHashCode(); ;
            this.itemID = itemID;
        }
    }
}