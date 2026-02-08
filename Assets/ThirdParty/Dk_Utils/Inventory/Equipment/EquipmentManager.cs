using UnityEngine;
using System.Collections.Generic;

namespace Dk_Utils.Inventory
{
    public class EquipmentManager : MonoBehaviour
    {
        private List<MountPoint> mountPoints;
        private List<EquipBone> equipBones;

        private void Awake() {
            mountPoints = new List<MountPoint>(GetComponentsInChildren<MountPoint>());
            equipBones = new List<EquipBone>(GetComponentsInChildren<EquipBone>());
        }

        public bool Equip(EquipmentItem equipemntItem) {
            if (equipemntItem == null) {
                return false;
            }
            
            if (equipemntItem.equipBone != EquipBones.None) {
                foreach (var equipBone in equipBones) {
                    if (equipBone.Equip(equipemntItem)) {
                        return true;
                    }
                }
            }
            return false;
        }

        public void Unequip(EquipmentItem equipemntItem) {
            if (equipemntItem == null) {
                return;
            }
            
            foreach (var equipBone in equipBones) {
                if (equipBone.equipmentItem == equipemntItem) {
                    equipBone.Unequip();
                    return;
                }
            }
        }

        //public bool Mount(EquipableItem equippable) {
        //    if (equippable == null) {
        //        return false;
        //    }
        //    if (equippable.MountPoint != MountPoints.None) {
        //        foreach (var mountPoint in mountPoints) {
        //            if (mountPoint.Mount(equippable)) {
        //                return true;
        //            }
        //        }
        //    }
        //    return false;
        //}

        //public void Dismount(EquipableItem equippable) {
        //    if (equippable == null) {
        //        return;
        //    }
            
        //    foreach (var mountPoint in mountPoints) {
        //        if (mountPoint.equippable == equippable) {
        //            mountPoint.Dismount();
        //            return;
        //        }
        //    }
        //}

        public bool CanEquip(EquipmentItem equipmentItem) {
            if (equipmentItem == null) {
                return false;
            }
            
            if (equipmentItem.equipBone != EquipBones.None) {
                foreach (var equipBone in equipBones) {
                    if (!equipBone.isEquipped && equipBone.equipBone == equipmentItem.equipBone) {
                        return true;
                    }
                }
            }
            return false;
        }

        //public bool CanMount(EquipableItem equippable) {
        //    if (equippable == null) {
        //        return false;
        //    }
            
        //    if (equippable.MountPoint != MountPoints.None) {
        //        foreach (var mountPoint in mountPoints) {
        //            if (!mountPoint.isEquipped && mountPoint.mountPoint == equippable.MountPoint) {
        //                return true;
        //            }
        //        }
        //    }
        //    return false;
        //}
    }

}