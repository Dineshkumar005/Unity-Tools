using log4net.Util;
using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wrap Agent", story: "Warp [Agent]", category: "Action/Agent", id: "47b907ccda464a7853a1e803cbd6705c")]
    public partial class WrapAgentAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;

        protected override Status OnStart() {
            if(Agent.Value == null) {
                return Status.Failure;
            }

            if(Agent.Value.TryGetComponent(out NavMeshAgent agent)) {
                if (!agent.isOnNavMesh) {
                    Debug.LogWarning($"{Agent.Value.name}: NavMeshAgent not on NavMesh — teleporting to nearest NavMesh surface...");
                    if (NavMesh.SamplePosition(Agent.Value.transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas)) {
                        agent.Warp(hit.position);
                    }
                    else {
                        Debug.LogError($"{Agent.Value.name}: Could not find valid NavMesh near position!");
                        return Status.Failure;
                    }
                }
            }

            return Status.Success;
        }

        protected override Status OnUpdate() {
            return Status.Success;
        }

        protected override void OnEnd() {
        }
    }

}