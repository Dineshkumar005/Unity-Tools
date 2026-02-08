using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;
using Dk_Utils.AI;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Set Agent's Navigation State", story: "Set [Agent] 's Navigation [State]", category: "Flow", id: "43bbc33cca72ca9f63b0562de8581cf6")]
    public partial class SetAgentNavigationState : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationState> State;


        protected override Status OnStart() {
            if (Agent.Value == null) {
                return Status.Failure;
            }

            if (Agent.Value.TryGetComponent(out NavMeshAgent agent)) {
                if (!agent.enabled) {
                    State.Value = AgentNavigationState.Disabled;
                }
                else if (agent.isOnNavMesh) {
                    State.Value = AgentNavigationState.NavMesh;
                }
                else if (agent.isOnOffMeshLink) {
                    State.Value = AgentNavigationState.NavLink;
                }
                else {
                    State.Value = AgentNavigationState.OffNavMesh;
                }
            }
            else {
                return Status.Failure;
            }

            return Status.Success;
        }
    }

}