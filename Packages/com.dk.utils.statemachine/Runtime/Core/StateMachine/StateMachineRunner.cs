using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public class StateMachineRunner : MonoBehaviour {

        public StateMachineDefinition StateDefinition;
        public BlackBoard blackBoard;


        public event Action<StateMachineRunner> onInitialize;
        public event Action<StateMachineRunner> onStart;


        [SerializeReference, HideInInspector]
        internal StateMachine StateMachine;

        private bool isInitialized = false;

        public StateMachineCallbacks callbacks { get; private set; } = new();


        public void InitializeStateMachine() {
            if (isInitialized) {
                return;
            }

            blackBoard.Initialize();
            StateMachine = StateDefinition.GenerateState() as StateMachine;
            StateMachine.Initialize(gameObject, callbacks, blackBoard);
            isInitialized = true;

            onInitialize?.Invoke(this);
        }

        private void Start() {
            StartStateMachine();
        }

        public StateMachine GetStateMachine() {
            if (!isInitialized) {
                InitializeStateMachine();
            }

            return StateMachine;
        }

        private void StartStateMachine() {
            if (!isInitialized && GetStateMachine() == null) {
                return;
            }

            if (StateMachine.Status != Status.Inactive) {
                return;
            }

            StateMachine.Start(StateMachine);
            onStart?.Invoke(this);
        }

        private void StopStateMachine() {
            if (StateMachine == null) {
                return;
            }

            StateMachine.End(StateMachine);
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
            if (isInitialized) {
                StartStateMachine();
            }
        }

        private void OnDestroy() {
            callbacks.OnDestroy.Invoke();
        }


#if UNITY_EDITOR
        private void OnDrawGizmos() {

            if (StateMachine == null || StateMachine.Status != Status.Running) {
                return;
            }

            StateMachine.OnDrawGizmos();

        }


        private void OnDrawGizmosSelected() {
            if (StateMachine == null || StateMachine.Status != Status.Running) {
                return;
            }

            StateMachine.OnDrawGizmosSelected();
        }
#endif
    }
}