using System;
using System.Collections;
using UnityEngine;

namespace Dk_Utils.AI {
    public class AIRotationHandler : MonoBehaviour {
        public bool disableLookAt;

        protected float rotationVel = 0f;
        protected float smoothTime = 0.12f;


        private Coroutine lookRoutine;

        public virtual Coroutine LookAtTarget(Vector3 target, float maxDuration, float smoothTimeMultiplier = 1f, Action<bool> onComplete = null) {
            if (lookRoutine != null) {
                StopCoroutine(lookRoutine);
            }
            lookRoutine = StartCoroutine(LookAtRoutine(target, maxDuration, smoothTimeMultiplier, onComplete));
            return lookRoutine;
        }

        private IEnumerator LookAtRoutine(Vector3 target, float maxDuration, float smoothTimeMultiplier = 1f, Action<bool> onComplete = null) {
            float timeElapsed = 0f;
            Vector3 targetDir = (target - transform.position).normalized;

            // Dynamically calculate smoothTime based on duration
            // Smaller smoothTime = faster rotation, larger = slower
            float rotationSmoothTime = .12f * smoothTimeMultiplier;
            float rotationVel = 0f;

            while (timeElapsed < maxDuration) {
                timeElapsed += Time.deltaTime;

                targetDir = (target - transform.position).normalized;

                if (targetDir.sqrMagnitude < 0.01f) {
                    onComplete?.Invoke(true);
                    yield break;
                }

                float targetY = Mathf.Atan2(targetDir.x, targetDir.z) * Mathf.Rad2Deg;
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetY, ref rotationVel, rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0, angle, 0);

                yield return null;
            }

            // Final snap check
            onComplete?.Invoke(targetDir.sqrMagnitude < 0.01f);
        }

    }
}