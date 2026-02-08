using System;
using Unity.Behavior;
using UnityEngine;

namespace Dk_Utils.Behavior.Conditions {

    [Serializable, Unity.Properties.GeneratePropertyBag]
    [Condition(name: "Null Check", story: "[Target] is [Operator] Null", category: "Variable Conditions", id: "d5b9cbdfb1d03773e5b87a37f32d3644")]
    public partial class NullCheckCondition : Condition {

        [SerializeReference] public BlackboardVariable<GameObject> Target;

        [Comparison(comparisonType: ComparisonType.Boolean)]
        [SerializeReference] public BlackboardVariable<ConditionOperator> Operator;

        public override bool IsTrue() {
            return Operator == ConditionOperator.Equal ? Target.Value == null : Target.Value != null;
        }

        public override void OnStart() {
        }

        public override void OnEnd() {
        }
    }
}