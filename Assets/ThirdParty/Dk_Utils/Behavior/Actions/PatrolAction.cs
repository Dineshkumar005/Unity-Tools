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
    [NodeDescription(name: "Patrol", story: "[Agent] Patrols Along the [Waypoints]", category: "Action/Agent", id: "cc8fb3c317dd50e26a1e6e5e88a28bfb")]
    public partial class PatrolAction : Action {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<List<GameObject>> Waypoints;
        [SerializeReference] public BlackboardVariable<int> WaypointIndex;
        [SerializeReference] public BlackboardVariable<bool> StopOnWaypoints;

        [SerializeReference] public BlackboardVariable<float> StoppingDistance = new BlackboardVariable<float>(.2f);
        [SerializeReference] public BlackboardVariable<string> AnimatorSpeedParameter = new BlackboardVariable<string>("speed");
        [SerializeReference] public BlackboardVariable<bool> UseCollider = new(false);
        [SerializeReference] public BlackboardVariable<bool> UseRotator = new(false);
        [SerializeReference] public BlackboardVariable<float> RotatorSpeedMultiplier = new(1);

        private NavMeshAgent agent;
        private Animator animator;
        private Collider collider;
        private float colliderOffset;
        private Rotator rotator;

        private bool isRotationEnabled = false;


        protected override Status OnStart() {
            if (Agent.Value == null || Waypoints.Value == null) {
                return Status.Failure;
            }

            return Initialize();
        }

        private Status Initialize() {

            if (agent == null && !GameObject.TryGetComponent(out agent)) {
                return Status.Failure;
            }

            if (animator == null) {
                animator = GameObject.GetComponent<Animator>();
            }

            if(Waypoints.Value.Count <= 0) {
                return Status.Failure;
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

            UpdateNextWaypointPosition();
            return Status.Running;
        }

        private void UpdateNextWaypointPosition() {
            Vector3 targetPosition = CalculateNextWaypointPosition();
            agent.SetDestination(targetPosition);
            agent.CalculatePath(targetPosition, agent.path);

            if (UseRotator) {
                rotator.LootAtDirection(agent.path.corners[0], 2f, RotatorSpeedMultiplier);
            }
        }

        private Vector3 CalculateNextWaypointPosition() {
            if (UseCollider) {
                Collider targetCollider = Waypoints.Value[WaypointIndex].GetComponent<Collider>();
                if (targetCollider != null && targetCollider.enabled) {
                    return targetCollider.ClosestPoint(GameObject.transform.position);
                }
            }

            return Waypoints.Value[WaypointIndex].transform.position;
        }

        protected override Status OnUpdate() {
            if (UseRotator) {
                rotator.LootAtDirection(agent.desiredVelocity.normalized, 2f, RotatorSpeedMultiplier);
                if (!rotator.isDone) {
                    rotator.Update(Time.deltaTime);
                }
            }


            if (IsDestinationReached()) {

                if (StopOnWaypoints) {
                    agent.SetDestination(agent.transform.position);

                    UpdateAnimator();
                    return Status.Success;
                }
                else {
                    MoveToNextIndex();
                    UpdateNextWaypointPosition();
                }
            }

            UpdateAnimator();
            return Status.Running;
        }
        private void MoveToNextIndex() {
            WaypointIndex.Value = (WaypointIndex.Value + 1) % Waypoints.Value.Count;
        }

        private bool IsDestinationReached() {
            if(Waypoints.Value.Count <= 0) {
                return false;
            }

            if(Agent.Value.transform.position.FlatDistance(Waypoints.Value[WaypointIndex.Value].transform.position) < StoppingDistance + colliderOffset) {
                return true;
            }

            if(!agent.hasPath || agent.destination != Waypoints.Value[WaypointIndex.Value].transform.position) {
                return false;
            }

            return agent.pathEndPosition.FlatDistance(Agent.Value.transform.position) < StoppingDistance + colliderOffset; 
        }


        private void UpdateAnimator() {
            animator?.SetFloat(AnimatorSpeedParameter, agent.velocity.FlatMagnitude(), 0.25f, Time.deltaTime);
        }

        protected override void OnEnd() {
            if (IsDestinationReached()) {
                MoveToNextIndex();
            }

            animator?.SetFloat(AnimatorSpeedParameter, 0f);

            if (agent != null) {
                agent.SetDestination(agent.transform.position);
                agent.updateRotation = isRotationEnabled;
            }
        }

    }
}
