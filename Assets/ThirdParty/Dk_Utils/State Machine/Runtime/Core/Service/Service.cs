using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [System.Serializable]
    public abstract class Service : ScriptableObject {
        public RuntimeStateMachine RuntimeStateMachine {  get; private set; }
        public BlackBoard BlackBoard => RuntimeStateMachine.BlackBoard;
        public bool isInitialized { get; private set; } = false;


        [SerializeField]
        internal bool enabled = true;

        public bool Enabled => enabled;

        internal void SetStateMachine(RuntimeStateMachine runtimeStateMachine) {
            this.RuntimeStateMachine = runtimeStateMachine;
        }

        private bool isRunning = false;


        public void OnInitializeInternal() {
            if (isInitialized) {
                return;
            }

            isRunning = true;
            OnInitialize();
            isInitialized = true;
        }

        public virtual void OnInitialize() { }

        public void OnEndInternal() {
            if (isInitialized) {
                return;
            }

            isRunning = false;
            isInitialized = false;
            OnEnd();
        }

        public virtual void OnEnd() { }

        public void SetEnabled(bool enable) {
            if (enable == enabled) return;

            enabled = enable;

            if (enable && !isRunning) {
                isRunning = true;
                OnInitialize();
            } 
            else if (!enable && isRunning) {
                OnEnd();
                isRunning = false;
            }
        }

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

        public virtual Service GenerateRuntimeService(RuntimeStateMachine runtimeStateMachine) => Clone();

    }
}