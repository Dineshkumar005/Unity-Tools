#if HAS_NETCODE

using Unity.Netcode;

namespace Dk_Utils.StatSystem
{
    public partial struct StatData: INetworkSerializable {
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
            serializer.SerializeValue(ref id);
            serializer.SerializeValue(ref currentValue);
        }
    }
}

#endif