using UnityEngine;

namespace Dk_Utils.Inventory.Items
{
    public class ResourceItem : Item, IResourceManager 
    {
        [System.Serializable]
        public class ResourceItemData : ItemData {
            public int maxAmount = 1000;
            public int currentAmount = 0;
        }


        public override ItemData GenerateData() {
            if(data == null || data is not ResourceItemData) {
                data = new ResourceItemData();
            }
            return base.GenerateData();
        }


        public int Add(string resourceName, int amount) {
            if (name == resourceName) {
                ResourceItemData data = this.data as ResourceItemData;

                if (data.currentAmount + amount > data.maxAmount) {
                    int overflow = data.currentAmount + amount - data.maxAmount;
                    data.currentAmount = data.maxAmount;
                    return overflow;
                }
                else {
                    data.currentAmount += amount;
                }

                return 0;
            }
            return amount;
        }

        public int Get(string resourceName, int amount) {
            if (name == resourceName) {
                ResourceItemData data = this.data as ResourceItemData;

                if (data.currentAmount - amount < 0) {
                    int overflow = amount - data.currentAmount;
                    data.currentAmount = 0;
                    return overflow;
                }
                else {
                    data.currentAmount -= amount;
                }
            }
            return 0;
        }

        public bool Has(string resourceName, int amount = 1) {
            if (name == resourceName) {
                ResourceItemData data = this.data as ResourceItemData;

                if (data.currentAmount - amount < 0) {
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