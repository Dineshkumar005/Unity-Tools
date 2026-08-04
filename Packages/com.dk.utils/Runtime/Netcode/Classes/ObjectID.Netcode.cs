#if HAS_NETCODE

using System;
using UnityEngine;
using Unity.Netcode;

namespace Dk_Utils {
    public partial class ObjectID : MonoBehaviour{
        public bool useNetworkID;

        private void Awake() {
            if (useNetworkID && gameObject.TryGetComponent(out NetworkObject networkObject)){
                SetObjectID(networkObject.NetworkObjectId);
            }
        }
    }
}

#endif