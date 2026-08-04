
using NCalc;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public abstract class ValueProcessor : Modifier {

        public virtual float Calculate(float currenValue, float originalValue, float baseValue) {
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
                    return GetDerivedValue(currenValue, originalValue, baseValue);
                default:
                    return value;
            }
        }

        protected float GetDerivedValue(float currentValue, float originalValue, float baseValue) {
            void EvaluateParameter(string name, ParameterArgs args) {
                if (name == "Current") {
                    args.Result = currentValue;
                }
                else if (name == "Original") {
                    args.Result = originalValue;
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
    }
}