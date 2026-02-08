using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Set Rigidbody Kinenmatic", story: "Set [Rigidbody] kinematic [enable]", category: "Action/Agent", id: "4558a07261cffc88277e2083e446c06e")]
    public partial class SetRigidbodyKinematicAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Rigidbody;
        [SerializeReference] public BlackboardVariable<bool> Enable;
        [SerializeReference] public BlackboardVariable<bool> ResetVelocity = new(true);

        protected override Status OnStart() {
            if (Rigidbody.Value == null) {
                return Status.Failure;
            }

            if (Rigidbody.Value.TryGetComponent(out Rigidbody rb)) {
                rb.isKinematic = Enable;

                if (ResetVelocity) {
                    rb.angularVelocity = Vector3.zero;
                    rb.linearVelocity = Vector3.zero;
                }
            }

            return Status.Success;
        }
    }

}