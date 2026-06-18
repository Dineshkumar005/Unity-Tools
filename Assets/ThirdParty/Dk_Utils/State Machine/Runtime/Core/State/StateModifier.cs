using System;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [System.Serializable]
    [GeneratePropertyBag]
    public class StateModifier {

        protected State State { get; private set; }
        protected BlackBoard BlackBoard { get; private set; }

        public bool isInitialized { get; private set; } = false;


        public void Initialize(State state, BlackBoard blackBoard) {
            if(isInitialized || state == null) {
                return;
            }

            State = state;
            BlackBoard = blackBoard;

            OnInitialize();

            if(State.enabled && State.GetInvocationType() != StateInvocationType.Regular) {
                EnableTrigger(State.GetRuntimeStateMachine().StateCallbacks);
            }
            isInitialized = true;
        }

        protected virtual void OnInitialize() { }

        internal void DisposeInternal() {
            if(State == null) {
                return;
            }

            if (State.GetInvocationType() != StateInvocationType.Regular) {
                DisableTrigger(State.GetRuntimeStateMachine().StateCallbacks);
            }

            Dispose();

            State = null;
            BlackBoard = null;
            isInitialized = false;
        }

        protected virtual void Dispose() { }

        internal bool CanEnterInternal(StateTransition transition = null) {
            return CanEnter(transition);
        }


        public virtual bool CanEnter(StateTransition transition = null) {
            return true;
        }


        internal bool CanExitInternal(StateTransition transition = null) {
            return CanExit(transition);
        }


        public virtual bool CanExit(StateTransition transition = null) {
            return true;
        }

        public virtual void EnableTrigger(StateMachineCallbacks callbacks) { }
        public virtual void DisableTrigger(StateMachineCallbacks callbacks) { }


        protected void RequestTransition(StateTransition transition = null) {
            State.RequestTransition(transition);
        }


        protected T GetState<T>() where T : StateDefinition {
            if (State.definition == null) {
                return null;
            }

            return State.GetDefinition() as T;
        }



        #region Gizmos
        #if UNITY_EDITOR

        public virtual void OnDrawGizmos() { }
        public virtual void OnDrawGizmosSelected() { }

        #endif
        #endregion
    }
}