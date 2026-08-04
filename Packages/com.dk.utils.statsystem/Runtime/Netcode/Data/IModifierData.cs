#if HAS_NETCODE

using Unity.Netcode;

namespace Dk_Utils.StatSystem {

    public partial interface IModifierData : INetworkSerializable {

    }

    public partial class ActiveStatModifier {
        public partial struct ActiveModifierData : IModifierData {
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
                serializer.SerializeValue(ref id);
                serializer.SerializeValue(ref timeLeft);
            }
        }
    }

    public partial class PassiveStatModifier {
        public partial struct PassiveModifierData : IModifierData {
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
                serializer.SerializeValue(ref id);
            }
        }
    }

    public partial class CycleStatModifier {
        public partial struct CycleModifierData : IModifierData {
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
                serializer.SerializeValue(ref id);
                serializer.SerializeValue(ref timeLeft);
                serializer.SerializeValue(ref cycleTimeLeft);
            }
        }
    }

    public partial class DirectStatModifier {
        public partial struct DirectModifierData : IModifierData {
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
                serializer.SerializeValue(ref id);
                serializer.SerializeValue(ref timeLeft);
                serializer.SerializeValue(ref isValueCalculated);
                serializer.SerializeValue(ref calculatedValue);
            }
        }
    }

    public partial class ActiveValueProcessor {
        public partial struct ActiveProcessData : IModifierData {
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
                serializer.SerializeValue(ref id);
                serializer.SerializeValue(ref timeLeft);
            }
        }
    }
}


# endif