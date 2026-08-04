using UnityEngine;

namespace Dk_Utils.Saves {
    public class BaseObjectData {
        public string type;
        public string uniqueIdentifier;
        public GameObject prefab;
        public string targetObjectId;

        private void Awake() {
            type = GetType().AssemblyQualifiedName;
        }
    }
}