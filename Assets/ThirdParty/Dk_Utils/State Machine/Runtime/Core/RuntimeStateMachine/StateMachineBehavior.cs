using Unity.Properties;

namespace Dk_Utils.StateMachine {

    [System.Serializable, GeneratePropertyBag]
    public class StateMachineBehavior : StateBehavior {

        protected RuntimeStateMachine StateMachine => RuntimeState as RuntimeStateMachine;

        public override void PrepareToEnter(StateTransition transition) {
            EnterDefaultState();
        }

        public override void PrepareToExit(StateTransition transition) {
            if(StateMachine.CurrentState != null) {
                StateMachine.CurrentState.RequestExit();
            }
        }

        private void EnterDefaultState(RuntimeState from = null) {
            var nextState = StateMachine.DefaultState ?? StateMachine.GetNextState();
            nextState.RequestTransition(nextState.GetDefaultTransition(from));
        }

        public override void OnExit(StateTransition transition) {
            StateMachine.TransitionManager.StopTransition();
            base.OnExit(transition);
        }


        public override void SetEnabled(bool enable) {
            base.SetEnabled(enable);

            if (RuntimeState is not RuntimeStateMachine stateMachine) {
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

            var currentExitTransition = StateMachine.CurrentState?.GetDefaultTransition(StateMachine.CurrentState);

            if (StateMachine.CurrentState != null) {
                if (StateMachine.CurrentState.IsActive() && !StateMachine.CurrentState.CanExit(currentExitTransition)) {
                    return;
                }
            }

            bool exitCurrentState = StateMachine.CurrentState?.CanExit(currentExitTransition) ?? true;
            bool autoExitCurrentState = StateMachine.CurrentState?.autoExit ?? true;
            bool requestExit = exitCurrentState && autoExitCurrentState;


            foreach(var state in StateMachine.passiveStates) {
                var enterTransition = state.GetDefaultTransition(StateMachine.CurrentState);
                
                if(state == StateMachine.CurrentState || !state.CanEnter(enterTransition)) {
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
        }

        public override void UnregisterCallbacks(StateMachineCallbacks callbacks) {
            callbacks.PostUpdate -= CheckForPassiveStates;
        }
    }
}