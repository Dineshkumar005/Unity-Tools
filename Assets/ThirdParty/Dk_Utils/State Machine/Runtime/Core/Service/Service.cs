using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [System.Serializable]
    public abstract class Service : ScriptableObject {
        public StateMachine RuntimeStateMachine {  get; private set; }
        public BlackBoard BlackBoard => RuntimeStateMachine.BlackBoard;
        public bool isInitialized { get; private set; } = false;


        [SerializeField]
        internal bool enabled = true;

        public bool Enabled => enabled;

        internal void SetStateMachine(StateMachine runtimeStateMachine) {
            this.RuntimeStateMachine = runtimeStateMachine;
        }

        private bool isRunning = false;


        #region Initialize/Dispose
        internal void InitializeInternal() {
            if (isInitialized) {
                return;
            }

            isInitialized = true;
            OnInitialize();
        }

        protected virtual void OnInitialize() {

        }

        internal void DisposeInternal() {
            if (isInitialized) {
                return;
            }

            isInitialized = false;
            OnDispose();
        }

        protected virtual void OnDispose() {

        }

        #endregion



        #region Start/End

        internal void StartInternal() {
            if (!isInitialized || !enabled) {
                return;
            }

            isRunning = true;
            OnStart(RuntimeStateMachine.ServiceCallbacks);
        }

        protected virtual void OnStart(StateMachineCallbacks serviceCallbacks) { }


        internal void EndInternal() {
            if (!isInitialized || !isRunning) {
                return;
            }

            isRunning = false;
            OnEnd(RuntimeStateMachine.ServiceCallbacks);
        }

        protected virtual void OnEnd(StateMachineCallbacks serviceCallbacks) { }

        public void SetEnabled(bool enable) {
            if (enable == enabled) return;

            enabled = enable;

            if (enable && !isRunning) {
                StartInternal();
            } 
            else if (!enable && isRunning) {
                EndInternal();
            }
        }

        #endregion


        public virtual Service Clone() {
            var clone = ScriptableObject.Instantiate(this);
            return clone;
        }


        #region Gizmos
        #if UNITY_EDITOR

        public virtual void OnDrawGizmos() { }
        public virtual void OnDrawGizmosSelected() { }

        #endif
        #endregion

        public Type GetServiceTye() => GetType();

        public virtual Service GenerateService() {
            var clone = Clone();
            return clone;
        }

    }
}