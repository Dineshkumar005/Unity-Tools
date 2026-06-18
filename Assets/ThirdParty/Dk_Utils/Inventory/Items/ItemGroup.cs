using UnityEngine;
using System.Collections.Generic;
using System;

namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class ItemGroup
    {
        [SerializeField]
        private int id = Guid.NewGuid().GetHashCode();

        public string name = "New Group";
        public List<int> items = new List<int>();

        public int ID { get { return id; } }
    }
}