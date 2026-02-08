using UnityEngine;

namespace Dk_Utils.StateMachine {

    [System.Serializable]
    public class StateConfig {
        public int priority;
        public StateInvocationType InvocationType;
        public bool isActive;
        public bool loop = false;
        public bool enabled = true;

        public StateConfig Clone() {
            return new StateConfig {
                priority = priority,
                InvocationType = InvocationType,
                isActive = isActive,
                loop = loop,
                enabled = enabled
            };
        }
    }
}