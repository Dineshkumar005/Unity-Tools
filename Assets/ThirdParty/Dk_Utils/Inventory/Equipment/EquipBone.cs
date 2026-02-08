using Codice.CM.Common.Mount;
using UnityEngine;


namespace Dk_Utils.Inventory
{
    public class EquipBone : MonoBehaviour
    {
        public EquipBones equipBone;
        public GameObject instance;

        public EquipmentItem equipmentItem;

        public bool isEquipped => equipmentItem != null;

        public bool Equip(EquipmentItem equipmentItem)
        {
            if (equipmentItem == null) {
                return false;
            }
            if (equipmentItem.equipBone != equipBone) {
                return false; // Check if the equippable item is compatible with this mount point
            }

            instance = equipmentItem.equipInstance;
            this.equipmentItem = equipmentItem;
            instance.transform.SetParent(transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.SetActive(true);

            return true;
        }

        public void Unequip()
        {
            if (instance != null) {
                instance.SetActive(false);
                instance.transform.SetParent(null, false);
                instance = null;
            }
            equipmentItem = null;
        }
    }
}