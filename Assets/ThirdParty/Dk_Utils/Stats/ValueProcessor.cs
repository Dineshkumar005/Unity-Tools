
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
                default:
                    return value;
            }
        }

    }
}