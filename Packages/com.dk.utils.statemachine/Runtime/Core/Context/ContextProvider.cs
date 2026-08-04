using System;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [GeneratePropertyBag]
    public abstract class ContextProvider : ScriptableObject {
        public BlackBoard BlackBoard { get; private set; }

        [SerializeField]
        internal bool enabled = true;
        public bool Enabled => enabled;

        internal void SetBlackBoard(BlackBoard blackBoard) {
            this.BlackBoard = blackBoard;
        }

        private bool isInitialized = false;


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
            if (!isInitialized) {
                return;
            }

            isInitialized = false;
            OnDispose();
        }

        protected virtual void OnDispose() {

        }

        #endregion


        public void SetEnabled(bool enable) {
            if (enable == enabled) return;

            enabled = enable;
        }


        internal void UpdateContext() {
            if (!isInitialized || !enabled) {
                return;
            }

            OnUpdateContext();
        }
        public abstract void OnUpdateContext();

        public virtual ContextProvider Clone() {
            var clone = ScriptableObject.Instantiate(this);
            return clone;
        }

        public virtual ContextProvider GenerateRuntimeContext() {
            var clone = Clone();
            return clone;
        }

        #region Gizmos
#if UNITY_EDITOR

        public virtual void OnDrawGizmos() { }
        public virtual void OnDrawGizmosSelected() { }

#endif
        #endregion

        public Type GetServiceTye() => GetType();


    }
}