using Dk_Utils.AI;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Navigates To Target", story: "[Agent] Navigates to [Target]", category: "Action/Agent", id: "189de184f99ef0e7db8b443e4ad5fce5")]
    public partial class FollowTargetAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<GameObject> Target;

        [SerializeReference] public BlackboardVariable<float> StoppingDistance = new BlackboardVariable<float>(.2f);
        [SerializeReference] public BlackboardVariable<string> AnimatorSpeedParameter = new BlackboardVariable<string>("speed");
        [SerializeReference] public BlackboardVariable<float> UpdateInterval = new BlackboardVariable<float>(0.2f);
        [SerializeReference] public BlackboardVariable<bool> UseCollider = new(false);
        [SerializeReference] public BlackboardVariable<bool> UseRotator = new(false);
        [SerializeReference] public BlackboardVariable<float> RotatorSpeedMultiplier = new(1);


        // add conditions

        private NavMeshAgent agent;
        private Animator animator;
        private Collider collider;
        private float colliderOffset;
        private Rotator rotator;

        private float intervalTimer = 0;
        private bool isRotationEnabled = false;

        protected override Status OnStart() {
            if (Agent.Value == null || Target.Value == null) {
                return Status.Failure;
            }

            return Initialize();
        }

        private Status Initialize() {

            if(agent == null && !GameObject.TryGetComponent(out agent)) {
                return Status.Failure;
            }

            if (animator == null) {
                animator = GameObject.GetComponent<Animator>();
            }

            if (UseCollider) {
                collider = Agent.Value.GetComponentInChildren<Collider>();
                colliderOffset = Mathf.Max(collider.bounds.extents.x, collider.bounds.extents.z);
            }
            else {
                colliderOffset = 0f;
            }

            isRotationEnabled = agent.updateRotation;
            if (UseRotator) {
                agent.updateRotation = false;
                rotator = new Rotator(Agent.Value.transform);
            }

            if (IsDestinationReached()) {
                return Status.Success;
            }

            if (!UpdateTargetPosition()) {
                return Status.Failure;
            }
            return Status.Running;
        }

        private bool UpdateTargetPosition() {
            Vector3 targetPosition = CalculateTargetPosition();
            return agent.SetDestination(targetPosition);
        }

        private Vector3 CalculateTargetPosition() {
            if (UseCollider) {
                Collider targetCollider = Target.Value.GetComponent<Collider>();
                if (targetCollider != null && targetCollider.enabled) {
                    return targetCollider.ClosestPoint(GameObject.transform.position);
                }
            }

            return Target.Value.transform.position;
        }

        protected override Status OnUpdate() {

            if(Target.Value == null) {
                return Status.Failure;
            }

            intervalTimer -= Time.deltaTime;

            if (UseRotator) {
                rotator.Update(Time.deltaTime, agent.steeringTarget);
            }


            if(intervalTimer <= 0) {
                intervalTimer = UpdateInterval;

                UpdateTargetPosition();
            }

            if (IsDestinationReached()) {
                agent.SetDestination(agent.transform.position);

                UpdateAnimator();
                return Status.Success;
            }

            UpdateAnimator();
            return Status.Running;
        }

        private bool IsDestinationReached() {
            return Agent.Value.transform.position.FlatDistance(Target.Value.transform.position) < StoppingDistance + colliderOffset;
        }


        private void UpdateAnimator() {
            animator?.SetFloat(AnimatorSpeedParameter, agent.velocity.FlatMagnitude(), 0.25f, Time.deltaTime);
        }

        protected override void OnEnd() {
            animator?.SetFloat(AnimatorSpeedParameter, 0f);

            if (agent != null) {
                agent.SetDestination(agent.transform.position);
                agent.updateRotation = isRotationEnabled;
            }
        }

    }

}