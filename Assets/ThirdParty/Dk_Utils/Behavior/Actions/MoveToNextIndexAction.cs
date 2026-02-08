using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Move To Next Index", story: "Move [Index] To Next Index in [Size]", category: "Action", id: "ffaa21ff156e6379f036420d7832cccb")]
    public partial class MoveToNextIndexAction : Action {
        [SerializeReference] public BlackboardVariable<int> Index;
        [SerializeReference] public BlackboardVariable<int> Size;
        [SerializeReference] public BlackboardVariable<bool> Repeat = new(true);
        [SerializeReference] public BlackboardVariable<int> Increment = new(1);

        protected override Status OnStart() {
            if (Index == null) {
                return Status.Failure;
            }

            int nextIndex = Index.Value + Increment;
            if (nextIndex >= Size.Value || nextIndex < 0) {
                if (Repeat) {
                    Index.Value = Increment.Value >= 0 ? 0 : Size.Value - 1;
                    return Status.Success;
                }

                return Status.Failure;
            }

            Index.Value = nextIndex;
            return Status.Success;
        }
    }
}
