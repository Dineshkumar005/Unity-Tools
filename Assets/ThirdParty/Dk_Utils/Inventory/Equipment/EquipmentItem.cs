using Dk_Utils.Tools;
using Dk_Utils.Tools.ComponentActions;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public class EquipmentItem : UsableItem
    {
        public class EquipmentItemData : ItemData {
            public bool isEquipped = false;

            public EquipmentItemData(int itemID) : base(itemID) {
            }
        }


        public EquipBones equipBone;
        public GameObject equipPrefab;

        [HideInInspector]
        public GameObject equipInstance;

        public bool isEquipped {
            get => GetData<EquipmentItemData>()?.isEquipped ?? false;
            set {
                var data = GetData<EquipmentItemData>();
                if (data != null) {
                    data.isEquipped = value;
                }
            }
        }

        public List<ComponentAction> equipActions = new List<ComponentAction>();

        public bool CanEquip(Transform target)
        {
            return !isEquipped && target != null;
        }

        public void Equip(Transform target)
        {
            if (isEquipped || !target) {
                return;
            }

            if (equipActions.Count > 0) {
                foreach (var action in equipActions) {
                    action.Execute(target.gameObject);
                }
            }
        }

        public override ItemData CreateDataContainer() {
            return new EquipmentItemData(ID);
        }
    }
}