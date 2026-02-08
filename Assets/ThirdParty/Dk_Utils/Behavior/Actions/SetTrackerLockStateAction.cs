using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Dk_Utils.AI.Sensors;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Set Tracker Lock State", story: "[Lock] [Target] in Tracker", category: "Action/Agent", id: "dd531ec9623e94c624a046507a795f1b")]
    public partial class SetTrackerLockStateAction : Action {
        public enum LockState {
            Lock,
            Unlock
        }

        [SerializeReference] public BlackboardVariable<LockState> Lock;
        [SerializeReference] public BlackboardVariable<GameObject> Target;

        private TargetTracker tracker;

        protected override Status OnStart() {
            if (tracker == null) {
                tracker = GameObject.GetComponent<TargetTracker>();
                if (tracker == null) {
                    return Status.Failure;
                }
            }

            if (Lock == LockState.Lock) {
                if (Target.Value == null) {
                    return Status.Failure;
                }

                return tracker.LockTarget(Target.Value.transform) ? Status.Success : Status.Failure;
            }
            else {
                tracker.UnlockTarget();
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