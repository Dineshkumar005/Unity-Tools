#if HAS_NETCODE

using Unity.Netcode;

namespace Dk_Utils.StatSystem.Netcode {
        
    public struct DynamicStatSyncData : INetworkSerializeByMemcpy {
        public ulong id;
        public float currentValue;

        public DynamicStatSyncData(ulong id, float currentValue) {
            this.id = id;
            this.currentValue = currentValue;
        }

        public static implicit operator DynamicStatSyncData(Stat stat) {
            return new DynamicStatSyncData(stat.ID, stat.currentValue);
        }
    }
}

#endif
