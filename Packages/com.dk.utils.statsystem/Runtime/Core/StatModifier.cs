using NCalc;
using System;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public abstract class StatModifier : Modifier {

        public event Action<Modifier> OnDirty;

        public readonly bool isDynamicModifier = false;

        protected StatModifier(bool isDynamicModifier) {
            this.isDynamicModifier = isDynamicModifier;
        }

        protected override void UpdateClone(Modifier clone) {
            base.UpdateClone(clone);

            if(clone is StatModifier modifier) {
                modifier.OnDirty = null;
            }
        }

        public override void Enable() {
            base.Enable();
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
                case ValueType.Formula:
                    return GetDerivedValue(currenValue, baseValue);
                case ValueType.FormulaDynamic:
                    return GetDerivedValue(currenValue, baseValue);
                default:
                    return value;
            }
        }

        protected float GetDerivedValue(float currentValue, float baseValue) {
            void EvaluateParameter(string name, ParameterArgs args) {
                if (name == "Current") {
                    args.Result = currentValue;
                }
                else if (name == "Base") {
                    args.Result = baseValue;
                }
            }

            tracker.expression.EvaluateParameter += EvaluateParameter;
            var result = tracker.Evaluate();
            tracker.expression.EvaluateParameter -= EvaluateParameter;
            return result;
        }

        protected void SetDirty() {
            OnDirty?.Invoke(this);
        }

        protected override void OnDerivedStatChange() {
            SetDirty();
        }

        public override void Reset() {
            base.Reset();
            OnDirty = null;
        }
    }
}