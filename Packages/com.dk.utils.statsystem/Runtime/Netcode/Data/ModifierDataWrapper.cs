#if HAS_NETCODE

using Unity.Netcode;

namespace Dk_Utils.StatSystem.Netcode {
    public struct ModifierDataWrapper : INetworkSerializable {
        public ulong id;
        public IModifierData modifierData;

        public ModifierDataWrapper(IModifierData modifierData) {
            id = modifierData.GetID();
            this.modifierData = modifierData;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter {
            serializer.SerializeValue(ref id);

            if (serializer.IsWriter) {
                serializer.GetFastBufferWriter().WriteValueSafe(modifierData);
            }
            else if (serializer.IsReader) {
                modifierData = StatsDatabase.GetDataInstance(id);
                modifierData.NetworkSerialize(serializer);
            }
        }

        public static ModifierDataWrapper WrapData(Modifier modifier) {
            return new ModifierDataWrapper(modifier.GetModifierData());
        }

        public Modifier GetModifier() {
            var modifier = StatsDatabase.GetModifier(id);
            modifier.ApplyData(modifierData);
            return modifier;
        }
    }
}

#endif