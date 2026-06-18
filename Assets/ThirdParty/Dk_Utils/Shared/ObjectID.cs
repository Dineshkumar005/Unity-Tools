using System;
using UnityEngine;

namespace Dk_Utils {
    public partial class ObjectID : MonoBehaviour {

        [SerializeField] private string uniqueID;
        public event Action<string> OnObjectIDChanged;

        public string UniqueID => uniqueID;

        public void SetObjectID(string uniqueID) {
            this.uniqueID = uniqueID;
            OnObjectIDChanged?.Invoke(UniqueID);
        }
    }
}