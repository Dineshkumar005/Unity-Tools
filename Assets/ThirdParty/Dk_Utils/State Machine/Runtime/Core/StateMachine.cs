using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [CreateAssetMenu(fileName = "State Machine", menuName = "State Machine/v2/State Machine")]
    public class StateMachine : State {
        [HideInInspector, SerializeField]
        public BlackBoard BlackBoard;


        [HideInInspector, SerializeReference]
        internal List<State> states = new List<State>();


        [HideInInspector, SerializeField]
        internal List<Service> services;


        public IReadOnlyList<State> States => states;
        public IReadOnlyList<Service> Services => services;



        public override RuntimeState GenerateRuntimeState(RuntimeStateMachine stateMachine) {
            return new RuntimeStateMachine(Clone(), stateMachine);
        }

        protected override State Clone() {
            var clone = Instantiate(this);
            clone.BlackBoard = BlackBoard.Clone();
            return clone;
        }

        public virtual List<Service> GenerateRuntimeServices(RuntimeStateMachine runtimeStateMachine) {
            var runtimeServices = new List<Service>();
            foreach (var service in services) {
                runtimeServices.Add(service.GenerateRuntimeService(runtimeStateMachine));
            }
            return runtimeServices;
        }

        public virtual List<RuntimeState> GenerateRuntimeStates(RuntimeStateMachine runtimeStateMachine) {
            var runtimeStates = new List<RuntimeState>();
            foreach (State state in states) {
                runtimeStates.Add(state.GenerateRuntimeState(runtimeStateMachine));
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
                if(State is RuntimeStateMachine machine) {
                    return machine.DefaultState?.CanEnter(transition) ??
                        machine.GetNextState()?.CanEnter(transition) ??
                        false;
                }
                return false;
            }

            public override bool CanExit(StateTransition transition = null) {
                if (State is RuntimeStateMachine machine) {
                    return machine.CurrentState?.CanExit(transition) ?? true;
                }
                return true;
            }
        }
    }
}