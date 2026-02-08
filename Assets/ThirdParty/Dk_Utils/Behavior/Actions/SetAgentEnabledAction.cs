using System;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;
using Unity.Properties;

namespace Dk_Utils.Behavior.Actions {
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Set Agent Enabled", story: "Set [Enable] on Navmesh Agent of [Target]", category: "Action", id: "15cf9e135394f8ce9a2627495028a2aa")]
    public partial class SetAgentEnabledAction : Action {
    [SerializeReference] public BlackboardVariable<bool> Enable;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

        protected override Status OnStart() {
            if (Target.Value == null) {
                return Status.Failure;
            }

            if (Target.Value.TryGetComponent(out NavMeshAgent agent)) {
                agent.enabled = Enable;
                return Status.Success;
            }
            return Status.Failure;
        }
    }

}