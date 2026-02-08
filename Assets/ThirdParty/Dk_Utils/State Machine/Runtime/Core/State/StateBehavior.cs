using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [Serializable]
    public abstract class StateBehavior : ICloneable {

        public bool isInitialized { get; private set; } = false;
        public bool isInjected { get; internal set; } = false;

        protected RuntimeState RuntimeState { get; private set; }
        protected BlackBoard BlackBoard {
            get {
                if(RuntimeState is RuntimeStateMachine stateMachine) {
                    return stateMachine.BlackBoard;
                }
                return RuntimeState.runtimeStateMachine.BlackBoard;
            }
        }


        public void Initialize(RuntimeState runtimeState, BlackBoard blackBoard, StateMachineCallbacks callbacks) {
            if (isInitialized) {
                return;
            }

            this.RuntimeState = runtimeState;
            isInitialized = true;
            OnInitialize();
        }

        protected virtual void OnInitialize() { }
        protected virtual void OnDispose() { }

        public void Dispose() {
            if (RuntimeState == null) {
                return;
            }

            if (RuntimeState.runtimeStateMachine != null) {
                UnregisterCallbacks(RuntimeState.runtimeStateMachine.Callbacks);
            }

            OnDispose();
            
            RuntimeState = null;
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
            RuntimeState.RequestExit();
        }

        protected void RequestTransition(StateTransition transition = null) {
            RuntimeState.RequestTransition(transition);
        }

        public virtual object Clone() {
            return MemberwiseClone();
        }

        public virtual bool AutoExit() {
            return true;
        }

        protected T GetState<T>() where T : State {
            if (RuntimeState.definition == null) {
                return null;
            }

            return RuntimeState.GetDefinition() as T;
        }


        #region Gizmos
        #if UNITY_EDITOR

        public virtual void OnDrawGizmos() { }
        public virtual void OnDrawGizmosSelected() { }

        #endif
        #endregion
    }
}