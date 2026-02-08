using UnityEngine;
using System.Collections.Generic;

namespace Dk_Utils.Inventory
{
    public interface IResourceManager
    {
        int Add(string resourceName, int amount);

        int Get(string resourceName, int amount);

        public bool Has(string resourceName, int amount = 1);
    }
}