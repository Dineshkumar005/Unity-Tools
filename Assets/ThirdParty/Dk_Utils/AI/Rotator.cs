using UnityEngine;

namespace Dk_Utils.AI {

    [System.Serializable]
    public class Rotator {

        [System.Serializable]
        public class RotatorConfig {
            public float angleThreshold = 5f;
            public float sensitivity = 2.7f;
            public RotateMode rotateMode = RotateMode.Camera;
            public float rotationSmoothTime = 0.12f;

            [Header("Look Settings")]
            public float minPitch = -60;
            public float maxPitch = 60;
            public bool lockPitch = false;
        }


        public enum RotateMode {
            World,
            Local,
            Camera
        }

        public Transform transform { get; private set; }
        public float angleThreshold = 5f;
        public float sensitivity = 2.7f;
        public RotateMode rotateMode = RotateMode.Camera;
        private float rotationSmoothTime = 0.12f;

        [Header("Look Settings")]
        public float minPitch = -60;
        public float maxPitch = 60;
        public Transform cameraTarget;
        public bool lockPitch = false;

        private float yaw;
        private float pitch;


        private Vector3 targetDir;
        private float maxDuration;

        public bool isDone { get; private set; } = true;

        private float rotationVel = 0f;

        private float timeElapsed = 0f;
        public Camera camera { get; set; }

        public Rotator(Transform transform) {
            this.transform = transform;
        }

        public void SetTransform(Transform transform) {
            this.transform = transform;
            cameraTarget = transform.Find("CameraTarget");
        }

        public Rotator(Transform transform, Camera camera, float sensitivity = 2.5f) {
            this.transform = transform;
            this.camera = camera;
            this.sensitivity = sensitivity;
        }

        public void SetConfig(RotatorConfig config) {
            angleThreshold = config.angleThreshold;
            sensitivity = config.sensitivity;
            rotateMode = config.rotateMode;
            rotationSmoothTime = config.rotationSmoothTime;

            minPitch = config.minPitch;
            maxPitch = config.maxPitch;
            lockPitch = config.lockPitch;
        }

        public void LootAtTarget(Vector3 target, float maxDuration = float.MaxValue, float smoothTimeMultiplier = 1f) {
            this.targetDir = (target - transform.position).normalized;
            this.maxDuration = maxDuration;
            this.rotationSmoothTime = smoothTimeMultiplier;

            timeElapsed = 0;
            isDone = false;
            rotationVel = 0f;
        }

        public void LootAtDirection(Vector3 targetDirection, float maxDuration, float smoothTimeMultiplier = 1f) {
            this.targetDir = targetDirection;
            this.maxDuration = maxDuration;
            this.rotationSmoothTime = smoothTimeMultiplier;

            timeElapsed = 0;
            isDone = false;
            rotationVel = 0f;
        }



        public void Update(float deltaTime, Vector3 target) {
            this.targetDir = (target - transform.position).normalized;

            float targetY = Mathf.Atan2(targetDir.x, targetDir.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetY, ref rotationVel, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0, angle, 0);
        }

        public void UpdateOnLook(Vector2 input) {
            if (input.magnitude < 0.1f) {
                return;
            }

            float deltaYaw = input.x * sensitivity;
            yaw += deltaYaw;
            yaw = Mathf.Clamp(yaw, -360, 360);

            if (!lockPitch) {
                float deltaPitch = input.y * sensitivity;
                pitch -= deltaPitch;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }
            else {
                pitch = 0;
            }



            //yaw = Mathf.SmoothDampAngle(
            //    transform.eulerAngles.y,
            //    yaw,
            //    ref rotationVel,
            //    rotationSmoothTime
            //);

            if(cameraTarget == null) {
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            else {
                cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0);
                //transform.rotation = Quaternion.Euler(0, yaw, 0);
            }

        }

        private float ClampAngle(float angle, float min, float max) {
            if (angle < -360f) angle += 360f;
            if (angle > 360f) angle -= 360f;
            return Mathf.Clamp(angle, min, max);
        }



        public void UpdateOnMove(Vector2 input) {
            var normalizedInput = input.normalized;
            if (normalizedInput.magnitude < 0.1f) {
                return;
            }

            float targetY = Mathf.Atan2(normalizedInput.x, normalizedInput.y) * Mathf.Rad2Deg;
            float smoothTime = rotationSmoothTime / Mathf.Max(sensitivity, 0.001f);

            switch (rotateMode) {
                case RotateMode.Local:
                    targetY += transform.eulerAngles.y;
                    break;
                case RotateMode.Camera:
                    targetY += camera.transform.eulerAngles.y;
                    break;
            }

            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetY, ref rotationVel, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0, angle, 0);
        }

        public void Update(float deltaTime) {
            if(isDone) {
                return;
            }

            if (timeElapsed > maxDuration) {
                isDone = true;
                return;
            }

            timeElapsed += deltaTime;

            float targetY = Mathf.Atan2(targetDir.x, targetDir.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetY, ref rotationVel, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0, angle, 0);

            float currentY = transform.eulerAngles.y;
            float angleDiff = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, targetY));

            if (IsLookingAtPointApprox(transform, transform.position + targetDir, angleThreshold)) {
                isDone = true;
            }
        }

        public static bool IsLookingAtPointApprox(Transform transform, Vector3 target, float angleThreshold = 1f) {
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return true; // same position

            toTarget.Normalize();

            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();

            // Compute angle difference
            float dot = Vector3.Dot(fwd, toTarget);
            float angle = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)) * Mathf.Rad2Deg;

            return angle <= angleThreshold;
        }

    }
}