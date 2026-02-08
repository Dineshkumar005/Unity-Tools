using UnityEngine;

namespace Dk_Utils.Inventory
{
    public class MountPoint : MonoBehaviour
    {
        public MountPoints mountPoint;

        public GameObject instance;
        public EquipmentItem equippable;

        public bool isEquipped => equippable != null;

        //public bool Mount(EquipmentItem equippable) {
        //    if (equippable == null) {
        //        return false;
        //    }
        //    if (equippable.MountPoint != mountPoint) {
        //        return false; // Check if the equippable item is compatible with this mount point
        //    }

        //    instance = equippable.equipInstance;
        //    this.equippable = equippable;
        //    instance.transform.SetParent(transform, false);
        //    instance.transform.localPosition = Vector3.zero;
        //    instance.transform.localRotation = Quaternion.identity;
        //    instance.transform.localScale = Vector3.one;
        //    instance.SetActive(true);

        //    return true;
        //}

        //public void Dismount() {
        //    if (instance != null) {
        //        instance.SetActive(false);
        //        instance.transform.SetParent(null, false);
        //        instance = null;
        //    }
        //    equippable = null;
        //}
    }
}
