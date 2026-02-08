using Dk_Utils.AI.Sensors;
using System;
using Unity.Behavior;
using UnityEngine;

namespace Dk_Utils.Behavior.Actions {
    [Serializable, Unity.Properties.GeneratePropertyBag]
    [Condition(name: "Is Target Visible", story: "Is [Target] is Visible ( use eyes [UseOrigin] )", category: "Conditions", id: "8ff59da9fc617f070dd084e99a1eb3bc")]
    public partial class IsTargetVisibleCondition : Condition {
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<bool> UseOrigin;

        private Eye eye;

        public override bool IsTrue() {
            if (Target.Value == null) {
                return false;
            }

            if (eye == null) {
                eye = GameObject.GetComponentInChildren<Eye>();
                if (eye == null) {
                    return false;
                }
            }
            return eye.IsTargetVisible(Target.Value.transform, UseOrigin);
        }
    }
}