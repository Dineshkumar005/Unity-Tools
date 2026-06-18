using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public interface IMasterItemManager : IItemManager
    {
        GameObject DropItem(string name, int amount);
        GameObject DropItem(Item item);
        void DropItems(List<Item> items);


        void PickUpItem(IItemManager source, string itemName, int amount = 1);
        void PickUpItems(IItemManager source, List<Item> items);
    }
}