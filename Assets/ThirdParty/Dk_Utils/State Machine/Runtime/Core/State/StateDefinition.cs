using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public abstract class StateDefinition : ScriptableObject {
        public StateConfig Config = new();
        

        public virtual void OnInitialize(StateMachine stateMachine) {}
        public virtual void OnDispose(StateMachine stateMachine) {}


        public abstract StateModifier GetStateModifier();
        public abstract List<StateBehavior> GetStateBehaviors();

        public virtual StateTransition GetDefaultStateTransition(State runtime) {
            return new InstantTransition() { To = runtime };
        }

        public virtual State GenerateState() {
            return new State(Clone());
        }

        protected virtual StateDefinition Clone() {
            var state = Instantiate(this);
            state.Config = Config.Clone();

            return state;
        }

        #region Gizmos
        #if UNITY_EDITOR

        public virtual void OnDrawGizmos() { }
        public virtual void OnDrawGizmosSelected() { }
        
        #endif
        #endregion

    }

}