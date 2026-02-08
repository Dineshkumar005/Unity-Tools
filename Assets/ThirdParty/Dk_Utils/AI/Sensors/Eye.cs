using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {

    public class Eye : Sensor {
        public struct TargetSightInfo {
            public bool isSighted;
            public Vector3 position;
            public Transform target;
        }

        public LayerMask targetMask;
        public Vector3 sightOffset;
        public float UpdateInterval;

        [Space]
        public Vector3 leftEyeOffset;
        public Vector3 rightEyeOffset;

        private Vector3 leftEye {
            get {
                return transform.right * leftEyeOffset.x + Vector3.up * leftEyeOffset.y + transform.forward * leftEyeOffset.z + transform.position;
            }
        }
        private Vector3 rightEye {
            get {
                return transform.right * rightEyeOffset.x + Vector3.up * rightEyeOffset.y + transform.forward * rightEyeOffset.z + transform.position;
            }
        }

        [Space]
        public LayerMask blockMask;
        public bool useOrigin = true;
        public bool useMultiCast = true;
        public float multiCastSpacing = .25f;
        public float multiCastSpreadRatio = 1.414f;
        public bool useSphereCast = true;
        public float sphereRadius = .11f;


#if UNITY_EDITOR
        [Header("Debug Settings")]

        public bool debug = false;
        public GameObject go;
#endif


        public Dictionary<Transform, bool> targetSighted = new();
        private Vector3 origin {
            get {
                return transform.right * sightOffset.x + Vector3.up * sightOffset.y + transform.forward * sightOffset.z + transform.position; 
            }
        }

        private float intervalTimer = 0;
        private float additionalRaycastDistance = 2f;


        private void OnTriggerEnter(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) != 0) {
                if (!targetSighted.ContainsKey(other.transform)) {
                    targetSighted[other.transform] = false;
    
                    onTargetDetected?.Invoke(other.transform);
                }

            }
        }

        private void OnTriggerStay(Collider other) {

            if ((targetMask.value & (1 << other.gameObject.layer)) != 0) {
                if (!targetSighted.ContainsKey(other.transform)) {
                    targetSighted[other.transform] = false;

                    onTargetDetected?.Invoke(other.transform);
                }

            }
        }

        private void OnTriggerExit(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) != 0) {
                targetSighted.Remove(other.transform);
            }
        }

        private void Update() {
            intervalTimer -= Time.deltaTime;
            if (intervalTimer > 0) {
                return;
            }

            intervalTimer = UpdateInterval;
            RefreshTargets();

            foreach (var t in targetSighted.ToList()) {

                if (t.Value) {
                    continue;
                }

                if(IsTargetAvailable(t.Key, out _)) {
                    targetSighted[t.Key] = true;
                }
            }
        }

        public override IEnumerable<(Transform, float)> GetAvailableTargets() {
            List<(Transform, float)> availableTargets = new();

            RefreshTargets();

            foreach (var target in targetSighted.Keys.ToList()) {

                if (IsTargetAvailable(target, out float distance)) {
                    availableTargets.Add((target, distance));
                }
            }

            return availableTargets;
        }

        public override bool IsTargetAvailable(Transform target, out float distance) {
            if(targetSighted.TryGetValue(target, out var available) && available) {
                Collider targetCollider = target.GetComponent<Collider>();
                distance = Vector3.Distance(origin, targetCollider.ClosestPoint(origin));
                return true;
            }

            if(IsTargetVisible(target, useOrigin)) {
                Collider targetCollider = target.GetComponent<Collider>();
                distance = Vector3.Distance(origin, targetCollider.ClosestPoint(origin));
                return true;
            }

            distance = -1;
            return false;
        }

        public bool IsTargetVisible(Transform target, bool useOrigin = false) {
            Collider targetCollider = target.GetComponent<Collider>();

            LayerMask mask = targetMask | blockMask;


            if (!useOrigin) {
                return IsTargetVisibleFromPoints(targetCollider, leftEye, mask) 
                    && IsTargetVisibleFromPoints(targetCollider, rightEye, mask);
            }

            return IsTargetVisibleFromPoints(targetCollider, origin, mask);
        }

        private bool IsTargetVisibleFromPoints(Collider target, Vector3 origin, LayerMask mask) {
            var distance = Vector3.Distance(origin, target.bounds.center) + GetMaxLengthInsideBounds(target);
            
            IEnumerable<Vector3> points = GetAllBoundPoints(origin, target);
            foreach (var point in points) {
                if (CheckRayCast(origin, point, target.transform, mask, distance + additionalRaycastDistance)) {
                    return true;
                }
            }

            return false;
        }

        public bool GetTargetSightInfo(Transform target, out TargetSightInfo info) {
            info = new TargetSightInfo() {
                target = target
            };

            if (!target) {
                return false;
            }

            Collider targetCollider = target.GetComponent<Collider>();
            var distance = Vector3.Distance(origin, targetCollider.bounds.center) + GetMaxLengthInsideBounds(targetCollider);

            LayerMask mask = targetMask | blockMask;


            IEnumerable<Vector3> points = GetAllBoundPoints(origin, targetCollider);
            foreach (var point in points) {
                Vector3 direction = (point - origin).normalized;

                Ray ray = new Ray(origin, direction);
                if (Physics.Raycast(ray, out RaycastHit hit, distance, mask)) {
                    if (hit.collider.transform == target) {

                        if (!useSphereCast) {
                            return true;
                        }
                        else if(Physics.SphereCast(ray, sphereRadius, out hit, distance, mask)) {
                            if (hit.collider.transform == target) {
                                info.isSighted = true;
                                info.position = hit.point;
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        private bool CheckRayCast(Vector3 origin, Vector3 point, Transform target, LayerMask mask, float distance) {
            Vector3 direction = (point - origin).normalized;

            Ray ray = new Ray(origin, direction);
            if (Physics.Raycast(ray, out RaycastHit hit, distance, mask)) {
                if (hit.collider.transform == target) {

                    if (!useSphereCast) {
                        return true;
                    }
                    else if(Physics.SphereCast(ray, sphereRadius, out hit, distance, mask)) {
                        if (hit.collider.transform == target) {
                            Debug.DrawLine(origin, hit.point, Color.green, 2f);

                            return true;
                        }
                    }
                }
            }

            return false;
        }


        public override void SetEnabled(bool enable) {
            enabled = enable;
        }

        private void RefreshTargets() {
            targetSighted
                .Where(kv => kv.Key == null)
                .Select(kv => kv.Key)
                .ToList()
                .ForEach(key => targetSighted.Remove(key));
        }

        private float GetMaxLengthInsideBounds(Collider collider) {
            Bounds b = collider.bounds;
            Vector3 min = b.min;
            Vector3 max = b.max;
            return Mathf.Max((max.x - min.x), (max.y - min.y), (max.z - min.z));

        }

        private IEnumerable<Vector3> GetAllBoundPoints(Vector3 origin, Collider collider) {
            if (!useMultiCast) {
                yield return collider.bounds.center;
                yield break;
            }


            Bounds b = collider.bounds;
            Vector3 center = b.center;
            Vector3 min = b.min;
            Vector3 max = b.max;

            var normal = (center - origin).normalized;

            //float maxLength = Mathf.Max((max.x - min.x), (max.y - min.y), (max.z - min.z));
            //int steps = Mathf.CeilToInt(maxLength * multiCastSpreadRatio / multiCastSpacing);

            float maxLength = GetMaxLengthInsideBounds(collider);
            int steps = Mathf.CeilToInt(maxLength * multiCastSpreadRatio / multiCastSpacing);

            // Determine two perpendicular axes on the plane
            Vector3 axisA = Vector3.Cross(normal, Vector3.up);
            if (axisA.sqrMagnitude < 0.001f)
                axisA = Vector3.Cross(normal, Vector3.right);
            axisA.Normalize();
            Vector3 axisB = Vector3.Cross(normal, axisA).normalized;

            // Top-left corner of the grid
            Vector3 planeOrigin = center - (axisA + axisB) * (steps * multiCastSpacing * 0.5f);

            for (int i = 0; i <= steps; i++) {
                for (int j = 0; j <= steps; j++) {
                    Vector3 point = planeOrigin + axisA * (i * multiCastSpacing) + axisB * (j * multiCastSpacing);
                    yield return point;
                }
            }
        }


        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(origin, 0.1f);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(rightEye, 0.1f);
            Gizmos.DrawSphere(leftEye, 0.1f);
        }


        private void OnDrawGizmos() {
            if (!debug) {
                return;
            }

            if (useOrigin) {
                DrawDebugGizmosFor(origin);
            }
            else {
                DrawDebugGizmosFor(leftEye);
                DrawDebugGizmosFor(rightEye);
            }
        }

        private void DrawDebugGizmosFor(Vector3 originPoint) {
            var collider = go.GetComponent<Collider>();

            if (go == null) {
                return;
            }

            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(originPoint, .1f);

            var normal = (originPoint - go.transform.position).normalized;


            Bounds b = collider.bounds;
            Vector3 center = b.center;
            Vector3 min = b.min;
            Vector3 max = b.max;


            float maxLength = Mathf.Max((max.x - min.x), (max.y - min.y), (max.z - min.z));
            int steps = Mathf.CeilToInt(maxLength * multiCastSpreadRatio / multiCastSpacing);

            // Determine two perpendicular axes on the plane
            Vector3 axisA = Vector3.Cross(normal, Vector3.up);
            if (axisA.sqrMagnitude < 0.001f)
                axisA = Vector3.Cross(normal, Vector3.right);
            axisA.Normalize();
            Vector3 axisB = Vector3.Cross(normal, axisA).normalized;

            // Top-left corner of the grid
            Vector3 origin = center - (axisA + axisB) * (steps * multiCastSpacing * 0.5f);

            LayerMask mask = targetMask | blockMask;
            var distance = Vector3.Distance(originPoint, center) + maxLength;


            for (int i = 0; i <= steps; i++) {
                for (int j = 0; j <= steps; j++) {
                    Vector3 point = origin + axisA * (i * multiCastSpacing) + axisB * (j * multiCastSpacing);

                    Vector3 direction = (point - originPoint).normalized;
                    Gizmos.color = Color.grey;

                    Ray ray = new Ray(originPoint, direction);
                    if (Physics.Raycast(ray, out RaycastHit hit, distance, mask)) {
                        if (hit.collider.transform == go.transform) {

                            if (useSphereCast && Physics.SphereCast(ray, sphereRadius, out hit, distance, mask)) {
                                if (hit.collider.transform == go.transform) {
                                    Gizmos.color = Color.green;
                                }

                            }
                        }
                    }
                    Gizmos.DrawSphere(point, 0.1f);
                }
            }
        }
    }

}