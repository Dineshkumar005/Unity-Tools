using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

namespace Dk_Utils.Behavior.Actions {
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Agent Fall", story: "[Agent] Fall", category: "Action/Agent", id: "89c75854000e05a415ddbf2653af559e")]
    public partial class AgentFallAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<float> maxWrapDistance;

        private NavMeshAgent agent;

        protected override Status OnStart() {
            if(Agent.Value == null) {
                return Status.Failure;
            }

            if(!Agent.Value.TryGetComponent(out agent)) {
                return Status.Failure;
            }

            return Status.Running;
        }

        protected override Status OnUpdate() {
            if (agent.isOnNavMesh) {
                return Status.Success;
            }

            if (NavMesh.SamplePosition(Agent.Value.transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas)) {
                if(Vector3.Distance(Agent.Value.transform.position, hit.position) < maxWrapDistance) {
                    agent.Warp(hit.position);
                    return Status.Success;
                }
            }

            return Status.Running;
        }
    }
}

