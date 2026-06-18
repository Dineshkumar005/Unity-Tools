using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public class StatData
    {
        public string name;
        public StatValueType valueType;
        public float baseValue = 0;
        public bool clamped = false;
        public float minValue = 0;
        public float maxValue = 0;
        public bool isDynamic = false;
        public float currentValue = 0;

        [SerializeReference]
        public List<StatModifier> statModifiers = new List<StatModifier>();

        [SerializeReference]
        public List<ValueProcessor> valueProcessors = new List<ValueProcessor>();
    }
}