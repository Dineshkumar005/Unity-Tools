using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;
using Dk_Utils.AI;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wander Around", story: "Look Around [Radius] for [Duration]", category: "Action/Agent", id: "4c1835c31cbd21626fef85b7b7363bf5")]
    public partial class WanderAroundAction : Action {

        public enum WanderMode {
            AnyWhere,
            Position,
            Target,
            Point
        }

        [SerializeReference] public BlackboardVariable<WanderMode> Mode = new(WanderMode.AnyWhere);
        [SerializeReference] public BlackboardVariable<float> Radius = new(1f);
        [SerializeReference] public BlackboardVariable<float> MaxRadius = new(3f);
        [SerializeReference] public BlackboardVariable<float> StoppingDistance = new(.4f);
        [SerializeReference] public BlackboardVariable<string> AnimatorSpeedParameter = new("speed");
        [SerializeReference] public BlackboardVariable<GameObject> Target = new();
        [SerializeReference] public BlackboardVariable<Vector3> Point = new();
        [SerializeReference] public BlackboardVariable<bool> UseRotator = new();

        private NavMeshAgent agent;
        private Animator animator;
        private Rotator rotator;

        private Vector3 initialPosition;

        protected override Status OnStart() {
            if (agent == null) {
                agent = GameObject.GetComponent<NavMeshAgent>();
                if (agent == null) {
                    return Status.Failure;
                }
            }

            if (animator == null) {
                animator = GameObject.GetComponent<Animator>();
            }

            initialPosition = GameObject.transform.position;
            if (UseRotator && rotator == null) {
                rotator = new(GameObject.transform);
            }

            Wander();
            return Status.Running;
        }

        public void Wander() {
            var randomPosition = GetNextWanderPosition();
            SetRandomPositionNear(randomPosition);
        }

        private Vector3 GetNextWanderPosition() {
            switch (Mode.Value) {
                case WanderMode.Target:
                    return Target.Value.transform.position;
                case WanderMode.Point:
                    return Point.Value;
                case WanderMode.Position:
                    return initialPosition;
            }
            return GameObject.transform.position;
        }

        private void SetRandomPositionNear(Vector3 position) {
            var randomPoint = UnityEngine.Random.insideUnitCircle;
            var randomPosition = new Vector3(randomPoint.x, 0, randomPoint.y) * UnityEngine.Random.Range(Radius, MaxRadius);

            NavMeshPath path = new();
            while (!agent.CalculatePath(agent.transform.position + randomPosition, path)) {
                randomPoint = UnityEngine.Random.insideUnitCircle;
                randomPosition = new Vector3(randomPoint.x, 0, randomPoint.y) * UnityEngine.Random.Range(Radius, MaxRadius);
            }

            agent.SetPath(path);
        }

        protected override Status OnUpdate() {

            rotator.Update(Time.deltaTime, agent.steeringTarget);
            UpdateAnimator();

            if (StoppingDistance > agent.remainingDistance || agent.stoppingDistance > agent.remainingDistance) {
                return Status.Success;
            }

            return Status.Running;
        }

        protected override void OnEnd() {
            UpdateAnimator(true);
        }


        private void UpdateAnimator(bool stopped = false) {
            if (animator != null) {
                if (stopped) {
                    animator.SetFloat(AnimatorSpeedParameter, 0f);
                }
                else {
                    float speed = new Vector2(agent.velocity.x, agent.velocity.z).magnitude;
                    animator.SetFloat(AnimatorSpeedParameter, speed, 0.25f, Time.deltaTime);
                }
            }
        }
    }

}