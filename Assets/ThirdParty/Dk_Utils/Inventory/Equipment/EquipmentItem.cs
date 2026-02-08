using Dk_Utils.UnityTools;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Inventory
{
    public class EquipmentItem : UsableItem
    {
        public class EquipmentItemData : ItemData {
            public bool isEquipped = false;
        }


        public EquipBones equipBone;
        public GameObject equipPrefab;

        [HideInInspector]
        public GameObject equipInstance;

        public bool isEquipped = false;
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

        public override ItemData GenerateData() {
            var data = new EquipmentItemData();
            UpdateData(data);
            return data;
        }

        protected override void UpdateData(ItemData data) {
            base.UpdateData(data);

            if (data is EquipmentItemData equipmentItemData) {
                equipmentItemData.isEquipped = isEquipped;
            }
        }
    }
}