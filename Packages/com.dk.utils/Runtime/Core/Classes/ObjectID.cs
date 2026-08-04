using System;
using UnityEngine;

namespace Dk_Utils {
    public partial class ObjectID : MonoBehaviour {
        [field: SerializeField] public string ObjectName { get; }
        public event Action<ulong> OnObjectIDChanged;

        private ulong? id;
        public ulong UniqueID {
            get {
                if (id == null) {
                    SetObjectIDFromName(ObjectName);
                }
                return id.Value;
            }
        }

        public void SetObjectIDFromName(string objectName) {
            if (string.IsNullOrEmpty(objectName)) {
                if (id.HasValue) {
                    return;
                }

                objectName = gameObject.name;
            }

            if(!ulong.TryParse(objectName, out var newID)) {
                id = (ulong) objectName.GetHashCode();
            } 

            OnObjectIDChanged?.Invoke(UniqueID);
        }

        public void SetObjectID(ulong uniqueID) {
            id = uniqueID;
            OnObjectIDChanged?.Invoke(uniqueID);
        }
    }
}