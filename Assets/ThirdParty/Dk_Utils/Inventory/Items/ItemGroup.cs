using UnityEngine;
using System.Collections.Generic;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class ItemGroup
    {
        public string groupName = "New Group";
        public List<Item> items = new List<Item>();
    }
}