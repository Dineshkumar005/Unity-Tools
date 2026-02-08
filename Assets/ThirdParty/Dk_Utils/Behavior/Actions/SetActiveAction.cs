using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Set Active", story: "Set Active State on [Target] to [Enabled]", category: "Action/GameObject", id: "bee86c76decdc03c15d78bc38c8ed70b")]
    public partial class SetActiveAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<bool> Enabled;

        protected override Status OnStart() {
            if (Target.Value == null) {
                return Status.Failure;
            }

            Target.Value.SetActive(Enabled);
            return Status.Success;
        }
    }
}

