using Dk_Utils.Extensions;
using System;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.GraphicsBuffer;


namespace Dk_Utils.AI {

    [RequireComponent(typeof(NavMeshAgent))]
    public class NavMeshLinkTraverser : MonoBehaviour {
        public bool updateRotation = true;
        public bool disableAgentDuringTraversal = true;
        public AnimationCurve traverseCurve = AnimationCurve.Linear(0, 0, 1, 1); // You can tweak for arc motion

        [Header("Animator")]
        public bool updateAnimator = true;
        public string groundedParameterName = "isGrounded";
        public string jumpParameterName = "jump";

        private NavMeshAgent agent;
        private Animator animator;
        private Rotator rotator;

        [field:SerializeField] public bool isTraversing { get; private set; }
        public Action<bool> onTraverse;

        private Coroutine coroutine;

        protected void Awake() {
            agent = GetComponent<NavMeshAgent>();
            rotator = new(transform);

            animator = GetComponent<Animator>();
        }

        void Update() {
            if (!agent.isOnOffMeshLink || isTraversing) {
                UpdateAnimator();
                return;
            }

            if (coroutine != null) {
                StopCoroutine(coroutine);
                coroutine = null;
            }

            coroutine = StartCoroutine(TraverseLink(agent.currentOffMeshLinkData));

            if (updateAnimator) {
                UpdateAnimator(true);
            }
        }
        private void UpdateAnimator(bool jump = false) {
            if (jump) {
                animator.SetTrigger(jumpParameterName);
            }
            animator.SetBool(groundedParameterName, agent.isOnNavMesh);
        }

        private System.Collections.IEnumerator TraverseLink(OffMeshLinkData data) {
            isTraversing = true;
            onTraverse?.Invoke(true);

            if (disableAgentDuringTraversal)
                agent.updatePosition = false;

            Vector3 startPos = agent.transform.position;
            Vector3 endPos = data.endPos + Vector3.up * agent.baseOffset;

            float traverseDuration = Vector3.Distance(startPos, endPos) / agent.speed;
            float timeElapsed = 0f;

            if (!Rotator.IsLookingAtPointApprox(transform, endPos, 5f)) {
                rotator.LootAtTarget(endPos, smoothTimeMultiplier: 0.2f);
            }

            while (timeElapsed < traverseDuration) {


                if (!agent.isOnNavMesh && !agent.isOnOffMeshLink || !agent.enabled) {
                    Complete(false);
                    yield break;
                }

                if (updateRotation && !rotator.isDone) {
                    rotator.Update(Time.deltaTime);
                }

                float t = timeElapsed / traverseDuration;
                float yOffset = traverseCurve.Evaluate(t);

                agent.transform.position = Vector3.Lerp(startPos, endPos, t) + Vector3.up * yOffset;

                timeElapsed += Time.deltaTime;
                yield return null;
            }


            agent.Warp(endPos);
            agent.CompleteOffMeshLink();

            Complete();
        }

        private void Complete(bool completed = true) {
            if (disableAgentDuringTraversal)
                agent.updatePosition = true;

            isTraversing = false;
            onTraverse?.Invoke(completed);
            coroutine = null;
        }

        public void Interrupt() {
            if (coroutine != null) {
                StopCoroutine(coroutine);
                coroutine = null;
                Complete(false);
            }
        }
    }
}