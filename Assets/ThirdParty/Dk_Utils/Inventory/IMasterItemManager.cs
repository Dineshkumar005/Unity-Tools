using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public interface IMasterItemManager : IItemManager
    {
        GameObject DropItem(Item item);
        void DropItems(List<Item> items);
    }
}