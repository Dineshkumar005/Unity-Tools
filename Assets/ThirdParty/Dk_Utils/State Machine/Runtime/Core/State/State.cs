using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public abstract class State : ScriptableObject {
        public StateConfig Config = new();
        

        public virtual void OnInitialize(RuntimeStateMachine stateMachine) {}

        public virtual void OnDispose(RuntimeStateMachine stateMachine) {}


        public abstract StateModifier GetStateModifier();
        public abstract List<StateBehavior> GetStateBehaviors();

        public virtual StateTransition GetDefaultStateTransition(RuntimeState runtime) {
            return new InstantTransition() { To = runtime };
        }

        public virtual RuntimeState GenerateRuntimeState(RuntimeStateMachine stateMachine) {
            return new RuntimeState(Clone(), stateMachine);
        }

        protected virtual State Clone() {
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