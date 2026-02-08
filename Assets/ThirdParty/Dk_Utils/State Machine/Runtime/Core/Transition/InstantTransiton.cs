namespace Dk_Utils.StateMachine {

#if UNITY_EDITOR
    [System.Serializable]
#endif
    public class InstantTransition : StateTransition {
        public override void StartTransition() {
            OnStatesReadyToSwitch += OnReadyToSwitch;
            base.StartTransition();

            if (TransitionManager.CanTransitionTo(this)) {
                PrepareStates();
            }
            else {
                BreakTransition();
            }
        }

        public override void BreakTransition() {
            base.BreakTransition();

            OnStatesReadyToSwitch -= OnReadyToSwitch;
        }

        protected void OnReadyToSwitch() {
            OnStatesReadyToSwitch -= OnReadyToSwitch;

            TransitionManager.SwitchStates();
            Complete();
        }
    }
}