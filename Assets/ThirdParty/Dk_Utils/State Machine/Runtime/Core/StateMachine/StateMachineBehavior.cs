using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [System.Serializable, GeneratePropertyBag]
    public class StateMachineBehavior : StateBehavior {

        protected StateMachine StateMachine => State as StateMachine;
        private readonly InstantTransition instantTransition = new InstantTransition();

        public override void PrepareToEnter(StateTransition transition) {
            EnterDefaultState();
        }

        public override void PrepareToExit(StateTransition transition) {
            if (StateMachine.CurrentState != null) {
                if (StateMachine.TransitionManager.CurrentTransition == null || StateMachine.TransitionManager.CurrentTransition.To != null) {

                    instantTransition.From = StateMachine.CurrentState;
                    StateMachine.TransitionManager.StartTransition(instantTransition);
                }
            }
        }

        private void EnterDefaultState(State from = null) {
            StateMachine.UpdateContext();

            var nextState = StateMachine.DefaultState ?? StateMachine.GetNextState(false);
            if(nextState == null) {
                Debug.LogWarning("No state found to enter");
                return;
            }

            // have requested state in sm, and use it when trig 

            StateMachine.TransitionManager.StartTransition(nextState.GetDefaultTransition(from));
        }

        public override void OnExit(StateTransition transition) {
            StateMachine.TransitionManager.StopTransition();
            base.OnExit(transition);
        }


        public override void SetEnabled(bool enable) {
            base.SetEnabled(enable);

            if (State is not StateMachine stateMachine) {
                return;
            }

            stateMachine.SetEnabled(enable);
        }

        public override void RegisterCallbacks(StateMachineCallbacks callbacks) {
            callbacks.PostUpdate += CheckForPassiveStates;
        }


        public void CheckForPassiveStates() {
            if (StateMachine.Status == Status.Inactive || StateMachine.TransitionManager.CurrentTransition != null) {
                return;
            }

            //var currentExitTransition = StateMachine.CurrentState?.GetDefaultTransition(StateMachine.CurrentState);

            if (StateMachine.CurrentState != null) {
                if (StateMachine.CurrentState.IsActive() && !StateMachine.CurrentState.CanExit(null)) {
                    return;
                }
            }

            bool exitCurrentState = StateMachine.CurrentState?.CanExit(null) ?? true;
            bool autoExitCurrentState = StateMachine.CurrentState?.autoExit ?? true;
            bool requestExit = exitCurrentState && autoExitCurrentState;


            foreach(var state in StateMachine.passiveStates) {
                var enterTransition = state.GetDefaultTransition(StateMachine.CurrentState);
                
                if(state == StateMachine.CurrentState && !state.CanLoop() || !state.CanEnter(enterTransition)) {
                    continue;
                }

                if (requestExit && StateMachine.TransitionManager.RequestTransition(enterTransition)) {
                    return;
                }

                if (StateMachine.CurrentState.GetPriority() < state.GetPriority()) {
                    StateMachine.TransitionManager.RequestTransition(enterTransition);
                    return;
                }
            }

            if (requestExit) {
                RequestExit();
            }
        }

        public override void UnregisterCallbacks(StateMachineCallbacks callbacks) {
            callbacks.PostUpdate -= CheckForPassiveStates;
        }

        public override bool AutoExit() {
            return StateMachine.CurrentState?.autoExit ?? true;
        }
    }
}