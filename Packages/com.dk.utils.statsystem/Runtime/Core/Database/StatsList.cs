using Dk_Utils.Attributes;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    [CreateAssetMenu(fileName = "Stats List", menuName = "Dk_Utils/Stats/Stats List")]
    public class StatsList : ScriptableObject{
        public string id;
        public bool isOverride;

        [SerializeReference, GenericList] public List<Stat> stats = new();
        [SerializeReference, GenericList] public List<StatModifier> statModifiers = new();
        [SerializeReference, GenericList] public List<ValueProcessor> valueProcessors = new();
    }
}
