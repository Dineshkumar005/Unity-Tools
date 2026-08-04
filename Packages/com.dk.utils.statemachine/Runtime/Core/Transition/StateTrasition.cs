using System;
namespace Dk_Utils.StateMachine {
    public abstract class StateTransition {
        public TransitionManager TransitionManager;

        public State From;
        public State To;

        public Status Status;

        public event Action<StateTransition> onTransitionEnd;
        public event Action<StateTransition> onTransitionBreak;
        public event Action<StateTransition> onTransitionStart;

        protected bool isFromStateReadyToSwitch;
        protected bool isToStateReadyToSwitch;

        protected event Action OnStatesReadyToSwitch;

        public void Initialize(TransitionManager transitionManager) {
            this.TransitionManager = transitionManager;
            Status = Status.Inactive;
        }


        public virtual void StartTransition() {
            Status = Status.Enter;
            onTransitionStart?.Invoke(this);

            isFromStateReadyToSwitch = false;
            isToStateReadyToSwitch = false;
        }


        public virtual void Complete() {
            Status = Status.Inactive;
            TransitionManager?.CompleteTransition();
            onTransitionEnd?.Invoke(this);
            TransitionManager = null;
        }


        public virtual void BreakTransition() {
            if (Status == Status.Inactive) {
                return;
            }


            if (From == To) {
                if (From is StateMachine sm) {
                    if (sm.TransitionManager.CurrentTransition != null) {
                        sm.TransitionManager.CurrentTransition.onTransitionEnd -= OnFromStateReady;
                        sm.TransitionManager.CurrentTransition.onTransitionEnd -= OnToStateReady;
                    }
                }

                From.PrepareToExit(this);
                From.Exit(this);
            }
            else {
                if (From is StateMachine fromSM) {
                    if (fromSM.TransitionManager.CurrentTransition != null) {
                        fromSM.TransitionManager.CurrentTransition.onTransitionEnd -= ExitFromOnStateReady;
                        fromSM.TransitionManager.CurrentTransition.onTransitionEnd -= OnFromStateReady;
                        fromSM.TransitionManager.CurrentTransition.onTransitionEnd -= OnToStateReady;
                    }

                }

                if (!isFromStateReadyToSwitch) {
                    From?.PrepareToExit(this);
                }

                From?.Exit(this);

                if (To is StateMachine toSM) {
                    if (toSM.TransitionManager.CurrentTransition != null) {
                        toSM.TransitionManager.CurrentTransition.onTransitionEnd -= OnFromStateReady;
                        toSM.TransitionManager.CurrentTransition.onTransitionEnd -= OnToStateReady;
                        toSM.TransitionManager.StopTransition();
                    }
                }

                if (isToStateReadyToSwitch) {
                    To?.PrepareToExit(this);
                    To?.Exit(this);
                }
            }

            Status = Status.Inactive;
            onTransitionBreak?.Invoke(this);
            onTransitionEnd?.Invoke(this);
            TransitionManager = null;
        }

        public virtual void PrepareStates() {
            if (From == To) {
                From.PrepareToExit(this);
                From.Exit(this);
                From.PrepareToEnter(this);

                if (From is StateMachine fromSM) {
                    if (fromSM.TransitionManager.CurrentTransition != null) {
                        fromSM.TransitionManager.CurrentTransition.onTransitionEnd += OnFromStateReady;
                        fromSM.TransitionManager.CurrentTransition.onTransitionEnd += OnToStateReady;
                    }
                }
                else {
                    isFromStateReadyToSwitch = true;
                    isToStateReadyToSwitch = true;
                }
            }
            else {
                bool isInterrupt = From != null && From.IsActive() && !From.CanExit(this);

                if (!isInterrupt) {
                    From?.PrepareToExit(this);
                }
                else {
                    isFromStateReadyToSwitch = true;
                }

                To?.PrepareToEnter(this);

                if (To is StateMachine toSM) {
                    if (toSM.TransitionManager.CurrentTransition != null) {
                        toSM.TransitionManager.CurrentTransition.onTransitionEnd += OnToStateReady;
                    }
                    else {
                        isToStateReadyToSwitch = true;
                    }
                }
                else {
                    isToStateReadyToSwitch = true;
                }

                if (isInterrupt) {
                    From?.Interrupt(this);
                }
                else {

                    if (From is StateMachine fromSM) {
                        if (fromSM.TransitionManager.CurrentTransition != null) {
                            fromSM.TransitionManager.CurrentTransition.onTransitionEnd += ExitFromOnStateReady;
                            fromSM.TransitionManager.CurrentTransition.onTransitionEnd += OnFromStateReady;
                        }
                        else {
                            isFromStateReadyToSwitch = true;
                            From?.Exit(this);
                        }
                    }
                    else {
                        isFromStateReadyToSwitch = true;
                        From?.Exit(this);
                    }
                }
            }

            TryInvokeReadyToSwitch();
        }

        protected void ExitFromOnStateReady(StateTransition transition) {
            From?.Exit(transition);
        }

        protected void OnFromStateReady(StateTransition transition) {
            isFromStateReadyToSwitch = true;

            transition.onTransitionEnd -= OnFromStateReady;
            OnStatesReadyToSwitch?.Invoke();
        }

        protected void OnToStateReady(StateTransition transition) {
            isToStateReadyToSwitch = true;

            transition.onTransitionStart -= OnToStateReady;
            TryInvokeReadyToSwitch();
        }


        protected void TryInvokeReadyToSwitch() {
            if (!isFromStateReadyToSwitch || !isToStateReadyToSwitch) {
                return;
            }

            OnStatesReadyToSwitch?.Invoke();
        }


        protected bool SwitchStates() {
            if (!isFromStateReadyToSwitch || !isToStateReadyToSwitch) {
                return false;
            }

            TransitionManager.SwitchStates();
            return true;
        }
    }
}