using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Dk_Utils.AI;

namespace Dk_Utils.Behavior.Actions {

    [System.Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Idle", story: "Stays Idle for [Duration]", category: "Action/Agent", id: "c88cd61f2f756c83eea69cb3c8d46622")]
    public partial class IdleAction : Action {
        [SerializeReference] public BlackboardVariable<float> Duration = new(1.5f);
        [SerializeReference] public BlackboardVariable<float> MaxDuration = new(2f);
        [SerializeReference] public BlackboardVariable<bool> RandomLooks = new(false);
        [SerializeReference] public BlackboardVariable<float> RotationSpeedMultiplier = new(0.7f);
        [SerializeReference] public BlackboardVariable<float> MinLookInterval = new(1.5f);


        //private AIRotationHandler rotationHandler;

        private Rotator rotator;
        //private Coroutine rotationHandle;

        private float idleTimer;
        private float nextLookTimer;

        protected override Status OnStart() {
            if (RandomLooks.Value) {
                if (rotator == null) {
                    rotator = new Rotator(GameObject.transform);
                }
            }

            idleTimer = Random.Range(Duration, MaxDuration);
            return Status.Running;
        }

        protected override Status OnUpdate() {
            idleTimer -= Time.deltaTime;

            if (idleTimer <= 0) {
                return Status.Success;
            }

            if (RandomLooks) {
                UpdateRandomLookUps();
            }


            return Status.Running;
        }

        private void UpdateRandomLookUps() {
            nextLookTimer -= Time.deltaTime;

            if (rotator.isDone && nextLookTimer <= 0) {
                LookAtRandomPoint();
            }

            rotator.Update(Time.deltaTime);
        }


        private void LookAtRandomPoint() {
            Vector2 randomPoint = Random.insideUnitCircle;
            Vector3 randomDir = new Vector3(randomPoint.x, 0, randomPoint.y).normalized;


            rotator.LootAtDirection(randomDir, float.MaxValue, RotationSpeedMultiplier);
            nextLookTimer = Random.Range(MinLookInterval, idleTimer);
        }
    }
}