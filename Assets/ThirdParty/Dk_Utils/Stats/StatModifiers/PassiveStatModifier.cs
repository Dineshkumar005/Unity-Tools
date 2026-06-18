using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public class PassiveStatModifier : StatModifier
    {
        public PassiveStatModifier(): base(false) { }

        public PassiveStatModifier(string name, string statName, ValueType valueType, StatusType category, int order, object source) : base(false) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.order = order;
        }

        public PassiveStatModifier(string name, string statName, ValueType valueType, StatusType category, object source) :
            this(name, statName, valueType, category, (int)valueType, source) {
        }
    }
}