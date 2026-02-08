using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;
using Dk_Utils.AI.Sensors;
using Action = Unity.Behavior.Action;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Look For Target", story: "Agent Looks for [Target]", category: "Action/Sensor", id: "3f41711e14886bcfab0f41cc6e91b8fc")]
    public partial class LookForTargetAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<bool> DisableCheckOnTargetFound = new(true);

        private TargetTracker tracker;

        protected override Status OnStart() {
            if (tracker == null) {
                tracker = GameObject.GetComponentInChildren<TargetTracker>();

                if (tracker == null) {
                    return Status.Failure;
                }
            }

            if (HasTarget()) {
                return Status.Success;
            }
            tracker.checkForTarget = true;

            return Status.Running;
        }


        private bool HasTarget() {
            if(!tracker.IsTargetLocked() && !tracker.checkForTarget) {
                return false;
            }

            if (tracker.target != null) {
                Target.Value = tracker.target.gameObject;

                if (DisableCheckOnTargetFound.Value) {
                    tracker.checkForTarget = false;
                }

                return true;
            }
            return false;
        }


        protected override Status OnUpdate() {
            return HasTarget() ? Status.Success : Status.Running;
        }

        protected override void OnEnd() {
            if (DisableCheckOnTargetFound.Value) {
                tracker.checkForTarget = false;
            }
        }
    }

}