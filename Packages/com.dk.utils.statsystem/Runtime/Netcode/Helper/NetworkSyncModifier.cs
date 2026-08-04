#if HAS_NETCODE

namespace Dk_Utils.StatSystem.Netcode {
    public class NetworkSyncModifier  : StatModifier {

        public NetworkSyncModifier() : base(true) {
            order = int.MaxValue;
        }

        public override float Calculate(float currenValue, float baseValue) {
            return value;
        }

        public override IModifierData GetModifierData() {
            return null;
        }

        public override IModifierData GetEmptyData() {
            return null;
        }

        public override void ApplyData(IModifierData modifierData) {

        }

        public void SetLastValue(float value) {
            this.value = value;
            SetDirty();
        }
    }
}

#endif