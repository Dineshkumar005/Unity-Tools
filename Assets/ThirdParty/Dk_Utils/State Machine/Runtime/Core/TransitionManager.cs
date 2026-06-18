using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public class TransitionManager {
        public StateTransition CurrentTransition;
        public StateMachine StateMachine;

        public Action<StateTransition> OnTransitionStart;
        public Action<StateTransition> OnTransitionEnd;

        public TransitionManager(StateMachine runtimeStateMachine) {
            StateMachine = runtimeStateMachine;
        }

        public virtual bool RequestTransition(StateTransition transition) {
            if (transition == null || !CanTransitionTo(transition)) {
                return false;
            }
            StartTransition(transition);
            return true;
        }

        public virtual void StartTransition(StateTransition transition) {
            if (transition == null) {
                return;
            }

            if (CurrentTransition != null && CurrentTransition.Status != Status.Inactive) {
                CurrentTransition.BreakTransition();
                SwitchStates();
            }
            CurrentTransition = transition;

            CurrentTransition.Initialize(this);
            CurrentTransition.onTransitionStart += OnTransitionStarted;
            CurrentTransition.onTransitionBreak += OnTransitionBroke;

            CurrentTransition.StartTransition();
        }

        protected virtual void OnTransitionStarted(StateTransition transition) {
            if (transition != CurrentTransition) {
                return;
            }

            OnTransitionEnd?.Invoke(transition);
            transition.onTransitionStart -= OnTransitionStarted;
        }

        protected virtual void OnTransitionBroke(StateTransition transition) {
            if(transition != CurrentTransition) {
                return;
            }

            OnTransitionEnd?.Invoke(CurrentTransition);
            OnTransitionEnd?.Invoke(CurrentTransition);

            CurrentTransition.onTransitionBreak -= OnTransitionBroke;
            CurrentTransition.onTransitionStart -= OnTransitionStarted;
            CurrentTransition = null;
            SwitchStates();
        }

        public virtual void StopTransition() {
            if(CurrentTransition == null) {
                return;
            }

            CurrentTransition.BreakTransition();
        }

        public void CompleteTransition() {
            OnTransitionEnd?.Invoke(CurrentTransition);
            CurrentTransition = null;
        }


        public virtual bool IsValidate(StateTransition transition) {
            var current = transition.From ?? StateMachine.CurrentState;
            if(!current?.CanExit(transition) ?? false) {
                if(transition.To == null || !transition.To.CanEnter(transition)) {
                    return false;
                }

                return current.GetPriority() <= current.GetPriority();
            }
            return transition.To?.CanEnter(transition) ?? true;
        }

        public virtual bool RequestExit(State state) {
            if(state == null || state != StateMachine.CurrentState || state.Status == Status.Inactive) {
                return false;
            }

            if(StateMachine.Status == Status.Inactive) {
                return false;
            }

            if (CurrentTransition?.From == state) {
                return false;
            }

            if(CurrentTransition?.To == state) {
                CurrentTransition.BreakTransition();
                return true;
            }

            /*
            if(StateMachine.Status == Status.Exit || StateMachine.Status == Status.Inactive) {
                if (StateMachine.runtimeStateMachine != null) {
                    StateMachine.runtimeStateMachine.RequestExit();
                }
                else {
                    StartTransition(new InstantTransition() { From = StateMachine.CurrentState });
                }
                return;
            }
            */

            var status = state.Status;
            if (state.CanExit()) {
                state.SetStatus(Status.Exit);

                State nextState = StateMachine.GetNextState();
                if(nextState != null) {
                    state.SetStatus(status);
                    StartTransition(nextState.GetDefaultTransition(state));
                    return true;
                }
            }

            if (StateMachine.RequestExit()) {
                return true;
            }

            state.SetStatus(status);
            return false;
        }

        public virtual bool CanTransitionTo(StateTransition transition, bool checkParentStateMachine = true) {
            if (transition == null) {
                return false;
            }

            // FSM inactive ? bubble upward
            if (StateMachine.Status == Status.Inactive && checkParentStateMachine) {
                var parent = StateMachine.StateMachine;
                if (parent == null ||
                    !parent.TransitionManager.CanTransitionTo(
                        StateMachine.GetDefaultTransition(transition.From))) {
                    return false;
                }
            }

            var from = transition.From;
            var to = transition.To;

            // Must originate from current state
            if (from != StateMachine.CurrentState) {
                return false;
            }

            // Target validation (only if present)
            if (to != null && !to.CanEnter(transition)) {
                return false;
            }

            // Loop protection
            if (from == to && to != null) {
                return from.CanLoop();
            }

            if (from == null) {
                return true;
            }

            // Exit permission (pure)
            if (!from.CanExit(transition)) {
                if(to == null) {
                    return false;
                }
            }

            if (from.autoExit || from.Status == Status.Exit) {
                return true;
            }

            // Active shield: only active ? active allowed
            if (from.IsActive()) {
                if (!from.autoExit && (to == null || !to.IsActive())) {
                    return false;
                }
            }

            // Priority arbitration (null target allowed)
            if (to != null) {
                return from.GetPriority() < to.GetPriority(); // <= 
            }

            return true;
        }



        public void PrepareStates() {
            var currentState = StateMachine.CurrentState;

            currentState?.PrepareToExit(CurrentTransition);

            if (currentState == CurrentTransition.To) {
                currentState?.Exit(CurrentTransition);
                CurrentTransition.To?.PrepareToEnter(CurrentTransition);
            }
            else {
                CurrentTransition.To?.PrepareToEnter(CurrentTransition);
                currentState?.Exit(CurrentTransition);
            }
        }

        public void SwitchStates() {
            StateMachine.SwitchState(CurrentTransition);
        }
    }
}