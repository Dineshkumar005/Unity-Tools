using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public partial struct StatData {
        public ulong id;
        public float currentValue;

        [SerializeReference]
        public List<IModifierData> modifiers;
    }
}