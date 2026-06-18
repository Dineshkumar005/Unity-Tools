using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [CreateAssetMenu(fileName = "State Machine", menuName = "State Machine/Definition", order = 1)]
    public class StateMachineDefinition : StateDefinition {
        [HideInInspector, SerializeField]
        public BlackBoard BlackBoard;


        [HideInInspector, SerializeReference]
        internal List<ContextProvider> contextProviders = new List<ContextProvider>();


        [HideInInspector, SerializeReference]
        internal List<StateDefinition> states = new List<StateDefinition>();


        [HideInInspector, SerializeField]
        internal List<Service> services;


        public IReadOnlyList<StateDefinition> States => states;
        public IReadOnlyList<Service> Services => services;



        public override State GenerateState() {
            return new StateMachine(Clone());
        }

        protected override StateDefinition Clone() {
            var clone = Instantiate(this);
            clone.BlackBoard = BlackBoard.Clone();
            return clone;
        }

        public virtual List<Service> GenerateRuntimeServices(StateMachine runtimeStateMachine) {
            var newServices = new List<Service>();
            foreach (var service in services) {
                var sv = service.GenerateService();
                sv.SetStateMachine(runtimeStateMachine);
                newServices.Add(sv);
            }
            return newServices;
        }

        public virtual List<ContextProvider> GenerateRuntimeContextProvider(StateMachine runtimeStateMachine) {
            var newContextProviders = new List<ContextProvider>();
            foreach (var contextProvider in contextProviders) {
                var cp = contextProvider.GenerateRuntimeContext();
                cp.SetBlackBoard(runtimeStateMachine.BlackBoard);
                newContextProviders.Add(cp);

            }
            return newContextProviders;
        }

        public virtual List<State> GenerateRuntimeStates(StateMachine runtimeStateMachine) {
            var runtimeStates = new List<State>();
            foreach (StateDefinition state in states) {
                var st = state.GenerateState();
                st.SetRuntimeStateMachine(runtimeStateMachine);
                if (st.GetInvocationType() != StateInvocationType.Trigger) {
                    runtimeStateMachine.passiveStates.Add(st);
                }

                runtimeStates.Add(st);
            }
            return runtimeStates;
        }

        public override StateModifier GetStateModifier() {
            return new StateMachineModifier();
        }

        public override List<StateBehavior> GetStateBehaviors() {
            return new List<StateBehavior>() { new StateMachineBehavior()};
        }


#if UNITY_EDITOR
        [System.Serializable]
#endif
        public class StateMachineModifier : StateModifier {
            public override bool CanEnter(StateTransition transition = null) {
                if(State is StateMachine machine) {
                    return machine.DefaultState?.CanEnter(transition) ??
                        machine.GetNextState(false)?.CanEnter(transition) ??
                        false;
                }
                return false;
            }

            public override bool CanExit(StateTransition transition = null) {
                if (State is StateMachine machine) {
                    return machine.CurrentState?.CanExit(transition) ?? true;
                }
                return true;
            }
        }


#if UNITY_EDITOR
        [ContextMenu("Reset BlackBoard")]
        internal void ResetBlackBoard() {
            BlackBoard.variables.Clear();
        }
#endif
    }
}