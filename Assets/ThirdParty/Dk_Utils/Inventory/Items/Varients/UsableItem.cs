using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.Tools;
using Dk_Utils.Tools.ComponentActions;


namespace Dk_Utils.Inventory
{
    [System.Serializable]
    public class UsableItem : Item
    {
        [System.Serializable]
        public class UsableItemData : ItemData {
            public bool inUse;
            public bool isUsed;

            public UsableItemData(int itemID) : base(itemID) {
                
            }
        }

        public bool inUse {
            get => GetData<UsableItemData>()?.inUse ?? false;
            set {
                var data = GetData<UsableItemData>();
                if (data != null) {
                    data.inUse = value;
                }
            }
        }

        public bool singleUse = false;
        public List<ComponentAction> useActions = new List<ComponentAction>();

        public virtual bool CanUse(GameObject user)
        {
            return !inUse;
        }

        public virtual void Use(GameObject user)
        {
            inUse = true;

            if (user != null && useActions.Count > 0) {
                foreach (var action in useActions) {
                    action.Execute(user);
                }
            }

            data.quantity = singleUse ? 0 : data.quantity - 1;

            if (data.quantity <= 0) {
                ItemDatabase.ReturnItem(this);
            }

            RaiseOnChangeEvent();
        }

        public override ItemData CreateDataContainer() {
            return new UsableItemData(ID);
        }
    }
}