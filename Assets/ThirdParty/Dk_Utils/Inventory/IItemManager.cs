using System;
using System.Collections.Generic;

namespace Dk_Utils.Inventory
{
    public interface IItemManager
    {
        void Initialize();


        bool AddItem(Item item);
        List<Item> AddItems(List<Item> newItems);


        Item GetItemById(int id, int amount = 1);

        Item GetItem(string itemName, int amount = 1);
        List<Item> GetItems(string itemName, int amount = 1);


        bool HasItem(string itemName, int amount = 1);

        List<string> GetAllItemNames();


        void UpdateData();
    }
}