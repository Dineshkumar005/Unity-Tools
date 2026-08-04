using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]

    // remove config and just use stat and clone
    public struct StatConfig {
        public ulong id;

        public string name;
        public float baseValue;

        // move to registry or rebuild from registry
        public string formula;
        public StatValueType valueType;
        public bool clamped;
        public float minValue;
        public float maxValue;
        public StatType statType;
        public float currentValue;
        public string[] tags;

        [SerializeReference]
        public List<StatModifier> statModifiers;

        [SerializeReference]
        public List<ValueProcessor> valueProcessors;
    }
}