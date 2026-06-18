using System;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public abstract class StatModifier : Modifier {

        public event Action<Modifier> OnDirty;

        public readonly bool isDynamicModifier = false;

        protected StatModifier(bool isDynamicModifier) {
            this.isDynamicModifier = isDynamicModifier;
        }

        public override void Enable() {
            base.Enable();
            SetDirty();
        }

        public virtual float Calculate(float currenValue, float baseValue) {
            if (!active) {
                return currenValue;
            }

            switch (valueType) {
                case ValueType.Flat:
                    return value + currenValue;
                case ValueType.PercentAdd:
                    return currenValue + baseValue * value / 100f;
                case ValueType.PercentMultiple:
                    return currenValue * (1 + value / 100f);
                default:
                    return value;
            }
        }

        protected void SetDirty() {
            OnDirty?.Invoke(this);
        }
    }
}