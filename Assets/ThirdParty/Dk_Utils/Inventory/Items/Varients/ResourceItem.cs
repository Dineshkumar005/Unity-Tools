using UnityEngine;

namespace Dk_Utils.Inventory.Items
{
    public class ResourceItem : Item // , IResourceManager 
    {
        public int Add(string resourceName, int amount) {
            if (name == resourceName) {
                if(maxStackSize < 0) {
                    data.quantity += amount;
                    return 0;
                }
                else if (data.quantity + amount > maxStackSize) {
                    int overflow = data.quantity + amount - maxStackSize;
                    data.quantity = maxStackSize;
                    return overflow;
                }
                else {
                    data.quantity += amount;
                }

                return 0;
            }
            return amount;
        }

        public int Get(string resourceName, int amount) {
            if (name == resourceName) {
                if (data.quantity - amount < 0) {
                    int overflow = amount - data.quantity;
                    data.quantity = 0;
                    return overflow;
                }
                else {
                    data.quantity -= amount;
                }
            }
            return 0;
        }

        public bool Has(string resourceName, int amount = 1) {
            if (name == resourceName) {
                if (data.quantity - amount < 0) {
                    return false;
                }
                else {
                    return true;
                }
            }
            return false;
        }
    }
}