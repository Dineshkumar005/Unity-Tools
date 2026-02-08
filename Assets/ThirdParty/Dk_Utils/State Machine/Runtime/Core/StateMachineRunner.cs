using Dk_Utils.Events;
using UnityEditorInternal;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public class StateMachineRunner : MonoBehaviour {

        public StateMachine StateMachine;

#if UNITY_EDITOR
        [SerializeReference, HideInInspector]
#endif
        internal RuntimeStateMachine RuntimeStateMachine;
        private bool isStarted = false;

        public StateMachineCallbacks callbacks { get; private set; } = new();

        private void Awake() {
            RuntimeStateMachine = StateMachine.GenerateRuntimeState(null) as RuntimeStateMachine;
            RuntimeStateMachine.Initialize(gameObject, callbacks);
        }

        private void Start() {
            isStarted = true;
            StartStateMachine();
        }

        private void StartStateMachine() {
            if (RuntimeStateMachine == null) {
                return;
            }

            RuntimeStateMachine.Start(RuntimeStateMachine);
        }

        private void StopStateMachine() {
            if (RuntimeStateMachine == null) {
                return;
            }

            RuntimeStateMachine.End(RuntimeStateMachine);
        }

        private void Update() {
            callbacks.PreUpdate.Invoke();
            callbacks.Update.Invoke();
            callbacks.PostUpdate.Invoke();
        }

        private void LateUpdate() {
            callbacks.LateUpdate.Invoke();
        }

        private void FixedUpdate() {
            callbacks.FixedUpdate.Invoke();
        }

        private void OnAnimatorMove() {
            callbacks.AnimatorMove.Invoke();
        }

        private void OnAnimatorIK(int layerIndex) {
            callbacks.AnimatorIK.Invoke(layerIndex);
        }

        private void OnTriggerEnter(Collider other) {
            callbacks.TriggerEnter.Invoke(other);
        }

        private void OnTriggerStay(Collider other) {
            callbacks.TriggerStay.Invoke(other);
        }

        private void OnTriggerExit(Collider other) {
            callbacks.TriggerExit.Invoke(other);
        }

        private void OnCollisionEnter(Collision collision) {
            callbacks.CollisionEnter.Invoke(collision);
        }

        private void OnCollisionStay(Collision collision) {
            callbacks.CollisionStay.Invoke(collision);
        }

        private void OnCollisionExit(Collision collision) {
            callbacks.CollisionExit.Invoke(collision);
        }

        private void OnDisable() {
            StopStateMachine();
        }

        private void OnEnable() {
            if(isStarted) {
                StartStateMachine();
            }
        }

        private void OnDestroy() {
            callbacks.OnDestroy.Invoke();
        }


        #if UNITY_EDITOR
        private void OnDrawGizmos() {

            if(RuntimeStateMachine == null || RuntimeStateMachine.Status != Status.Running) {
                return;
            }

            RuntimeStateMachine.OnDrawGizmos();

        }


        private void OnDrawGizmosSelected() {
            if (RuntimeStateMachine == null || RuntimeStateMachine.Status != Status.Running) {
                return;
            }

            RuntimeStateMachine.OnDrawGizmosSelected();
        }
        #endif
    }
}