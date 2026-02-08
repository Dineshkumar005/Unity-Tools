using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Random = UnityEngine.Random;
using Dk_Utils.AI;
using Dk_Utils.Extensions;
using Dk_Utils.AI.Sensors;
using UnityEngine.AI;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Attack", story: "[Agent] attacks [Target]", category: "Action/Agent", id: "90d7cfcf6cbadaf4e7cf1a97153bdb59")]
    public partial class AttackAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;
        [SerializeReference] public BlackboardVariable<float> Interval = new(1.5f);
        [SerializeReference] public BlackboardVariable<float> Range = new(1.5f);
        [SerializeReference] public BlackboardVariable<float> RotationSpeedMultiplier = new(0.7f);
        [SerializeReference] public BlackboardVariable<bool> UseEye = new(true);

        private ICombatSystem combatSystem;
        private Rotator rotator;
        private Transform transform => Agent.Value.transform;

        private float intervalTimer = 0f;
        private Eye eye;

        protected override Status OnStart() {
            if (Target.Value == null || Agent.Value == null) {
                return Status.Failure;
            }

            if (combatSystem == null) {
                combatSystem = GameObject.GetComponent<ICombatSystem>();
                if (combatSystem == null) {
                    return Status.Failure;
                }
            }

            if (UseEye) {
                if(eye == null) {
                    eye = GameObject.GetComponentInChildren<Eye>();
                    if (eye == null) {
                        return Status.Failure;
                    }
                }
            }

            if (rotator == null) {
                rotator = new Rotator(transform);
            }

            float distance = Vector3.Distance(transform.position, Target.Value.transform.position);
            if (distance > Range) {
                return Status.Failure;
            }

            intervalTimer = 0f;

            return Status.Running;
        }

        protected override Status OnUpdate() {
            if (Target.Value == null) {
                return Status.Success;
            }


            if (combatSystem.isAttacking) {
                return Status.Running;
            }
            else {
                intervalTimer -= Time.deltaTime;

                if (Vector3.Distance(transform.position, Target.Value.transform.position) > Range) {
                    return Status.Failure;
                }

                if (!rotator.isDone) {
                    rotator.Update(Time.deltaTime);
                }
                else {
                    if(!Rotator.IsLookingAtPointApprox(transform, Target.Value.transform.position, 5f)) {
                        rotator.LootAtTarget(Target.Value.transform.position, smoothTimeMultiplier: RotationSpeedMultiplier);
                    } 
                    else if(UseEye && !eye.IsTargetVisible(Target.Value.transform)) {
                        return Status.Failure;
                    }
                    else if (intervalTimer <= 0) {
                        combatSystem.Attack(Target.Value.transform);
                        intervalTimer = Interval;
                    }
                    
                }
            }

            return Status.Running;
        }

        protected override void OnEnd() {
            combatSystem?.Interrupt();
        }
    }

}