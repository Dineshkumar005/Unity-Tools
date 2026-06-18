using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [Serializable]
    public abstract class StateBehavior : ICloneable {

        public bool isInitialized { get; private set; } = false;
        public bool isInjected { get; internal set; } = false;

        protected State State { get; private set; }
        protected BlackBoard BlackBoard {
            get {
                if(State is StateMachine stateMachine) {
                    return stateMachine.BlackBoard;
                }
                return State.StateMachine.BlackBoard;
            }
        }


        public void Initialize(State state, BlackBoard blackBoard, StateMachineCallbacks callbacks) {
            if (isInitialized) {
                return;
            }

            this.State = state;
            isInitialized = true;
            OnInitialize();
        }

        protected virtual void OnInitialize() { }
        protected virtual void OnDispose() { }

        public void Dispose() {
            if (State == null) {
                return;
            }

            if (State.StateMachine != null) {
                UnregisterCallbacks(State.StateMachine.StateCallbacks);
            }

            OnDispose();
            
            State = null;
            isInitialized = false;
        }

        public bool Enabled { get; protected set; }


        public virtual void PrepareToEnter(StateTransition transition) { }
        public virtual void PrepareToExit(StateTransition transition) { }


        public virtual void OnEnter(StateTransition transition) { }
        public virtual void OnExit(StateTransition transition) { }


        public virtual void RegisterCallbacks(StateMachineCallbacks callbacks) { }
        public virtual void UnregisterCallbacks(StateMachineCallbacks callbacks) { }


        public virtual void OnInterrupt() { }



        public virtual void SetEnabled(bool enable) {
            this.Enabled = enable;
        }

        protected void RequestExit() {
            State.RequestExit();
        }

        protected void RequestTransition(StateTransition transition = null) {
            State.RequestTransition(transition);
        }

        public virtual object Clone() {
            return MemberwiseClone();
        }

        public virtual bool AutoExit() {
            return true;
        }

        protected T GetStateAs<T>() where T : StateDefinition {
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