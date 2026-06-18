using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {
    public class Eye : Sensor {
        public struct TargetSightInfo {
            public bool isSighted;
            public Vector3 position;
            public Transform target;
            public float lastSeen;
            public float distance;
        }

        public Vector3 sightOffset;
        public float UpdateInterval = 0.1f;
        public float maxSeenMemoryDuration = 5f;

        [Space]
        public Vector3 leftEyeOffset;
        public Vector3 rightEyeOffset;

        [Space]
        public bool useOrigin = true;
        public bool useMultiCast = true;
        public float multiCastSpacing = .25f;
        public float multiCastSpreadRatio = 1.414f;
        public float sphereRadius = .11f;

#if UNITY_EDITOR
        [Header("Debug Settings")]
        public bool debug = false;
        public GameObject go;
#endif

        internal Vector3 origin =>
            transform.right * sightOffset.x +
            Vector3.up * sightOffset.y +
            transform.forward * sightOffset.z +
            transform.position;

        internal Vector3 leftEye =>
            transform.right * leftEyeOffset.x +
            Vector3.up * leftEyeOffset.y +
            transform.forward * leftEyeOffset.z +
            transform.position;

        internal Vector3 rightEye =>
            transform.right * rightEyeOffset.x +
            Vector3.up * rightEyeOffset.y +
            transform.forward * rightEyeOffset.z +
            transform.position;

        public float maxDistance {
            get {
                return collider.bounds.max.FlatMagnitude();
            }
        }

        [NonSerialized] public Dictionary<Transform, TargetSightInfo> targetSighted = new();
        [NonSerialized] public Dictionary<Transform, Collider> targets = new();

        private float intervalTimer;
        private Collider collider;

        private static readonly RaycastHit[] _hitsBuffer = new RaycastHit[32];
        private static readonly List<Transform> _removeBuffer = new();
        private static readonly List<Transform> _targetsBuffer = new();
        private static readonly List<Collider> _targetCollidersBuffer = new();
        private static readonly List<AvailableTargetInfo> _availableTargetsBuffer = new();
        private readonly Dictionary<Transform, Collider[]> childTransforms = new Dictionary<Transform, Collider[]>();
        private readonly Dictionary<Collider, Transform> childColliderMap = new Dictionary<Collider, Transform>();

        #region Job
        internal int Id = -1;
        #endregion

        private void Awake() {
            collider = GetComponent<Collider>();
            VisionManager.Instance.Register(this);
        }

        private void OnEnable() {
            Clear();
        }

        private void Clear() {
            targetSighted.Clear();
            targets.Clear();
            childColliderMap.Clear();
            childTransforms.Clear();
        }

        #region Trigger Handling

        private void OnTriggerEnter(Collider other) {
            TryRegisterTarget(other);
        }

        private void OnTriggerStay(Collider other) {
            TryRegisterTarget(other);
        }

        private void OnTriggerExit(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) != 0) {
                Remove(other.transform);
            }
        }

        private void TryRegisterTarget(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) == 0)
                return;

            if (!targetSighted.ContainsKey(other.transform)) {
                Add(other.transform, other);
                onTargetDetected?.Invoke(other.transform);
            }
        }

        #endregion

        #region Job

        internal List<Collider> GetTargetColliders() {
            _targetCollidersBuffer.BufferValues(targets);
            return _targetCollidersBuffer;
        }

        internal int GetTargetCount() {
            return targets.Count;
        }

        internal void ProcessHit(RaycastHit hit) {
            if (!childColliderMap.TryGetValue(hit.collider, out var target)) {
                return;
            }


            var info = targetSighted[target];
            if (!Mathf.Approximately(Time.time, info.lastSeen)) {
                info.distance = hit.distance;
            }
            else {
                if (hit.distance < info.distance) {
                    info.distance = hit.distance;
                }
            }

            info.lastSeen = Time.time;
            info.target = target;
            info.isSighted = true;

            targetSighted[target] = info;
        }

        #endregion


        private void Update() {
            intervalTimer -= Time.deltaTime;
            if (intervalTimer > 0)
                return;

            intervalTimer = UpdateInterval;

            RefreshTargets();
        }

        public override List<AvailableTargetInfo> GetAvailableTargets() {
            _targetsBuffer.BufferKeys(targetSighted);

            _availableTargetsBuffer.Clear();

            for (int i = 0; i < _targetsBuffer.Count; i++) {
                var target = _targetsBuffer[i];
                if (IsTargetAvailable(target, out float distance))
                    _availableTargetsBuffer.Add(new AvailableTargetInfo(target, distance));
            }

            return _availableTargetsBuffer;
        }

        public override bool IsTargetAvailable(Transform target, out float distance) {
            if (!targets.TryGetValue(target, out var targetCollider)) {
                distance = -1;
                return false;
            }

            if (targetSighted[target].isSighted) {
                distance = Vector3.Distance(origin, targetCollider.ClosestPoint(origin));
                return true;
            }

            //if (IsTargetVisible(targetCollider, useOrigin)) {
            //    distance = Vector3.Distance(origin, targetCollider.ClosestPoint(origin));
            //    return true;
            //}

            distance = -1;
            return false;
        }

        #region Visibility


        public bool HasLineOfSight(Transform target) {
            if (target.TryGetComponent(out Collider collider)) {
                return HasLineOfSight(collider);
            }
            return false;
        }

        public override bool HasLineOfSight(Collider target) {
            if (!target)
                return false;

            LayerMask mask = targetMask | blockMask;

            Vector3 origin = transform.position + transform.TransformDirection(sightOffset);
            Vector3 targetPos = target.bounds.center;

            Vector3 direction = targetPos - origin;
            float distance = direction.magnitude;

            if (distance <= 0.001f)
                return true;

            direction /= distance; // normalize

            Ray ray = new Ray(origin, direction);

            int hitCount = Physics.SphereCastNonAlloc(
                ray,
                sphereRadius,
                _hitsBuffer,
                maxDistance,
                mask
            );

            Debug.DrawRay(origin, direction * distance, Color.red, 0.1f);

            int closestIndex = _hitsBuffer.GetClosestHitIndex(hitCount, transform);
            if (closestIndex == -1)
                return false;

            Transform hit = _hitsBuffer[closestIndex].transform;

            return hit.transform.root == target.transform.root || hit.IsChildOf(target.transform);
        }

        #region Grid Sampling
        private static readonly List<Vector3> _pointsBuffer = new();

        private List<Vector3> GetAllBoundPoints(Vector3 eyeOrigin, Collider collider) {
            _pointsBuffer.Clear();

            Bounds b = collider.bounds;
            Vector3 center = b.center;

            if (!useMultiCast) {
                _pointsBuffer.Add(center);
                return _pointsBuffer;
            }

            Vector3 normal = (eyeOrigin - center).normalized;

            float maxLength = Mathf.Max(b.size.x, b.size.y, b.size.z);
            int steps = Mathf.CeilToInt(maxLength * multiCastSpreadRatio / multiCastSpacing);

            Vector3 axisA = Vector3.Cross(normal, Vector3.up);
            if (axisA.sqrMagnitude < 0.001f)
                axisA = Vector3.Cross(normal, Vector3.right);

            axisA.Normalize();
            Vector3 axisB = Vector3.Cross(normal, axisA).normalized;

            float halfSize = steps * multiCastSpacing * 0.5f;

            Vector3 planeOrigin =
                center
                - axisA * halfSize
                - axisB * halfSize;

            for (int i = 0; i <= steps; i++) {
                for (int j = 0; j <= steps; j++) {
                    _pointsBuffer.Add(
                        planeOrigin
                        + axisA * (i * multiCastSpacing)
                        + axisB * (j * multiCastSpacing)
                    );
                }
            }

            return _pointsBuffer;
        }

        #endregion

        public override int GetTargetPosition(Collider target, out Vector3 targetPosition) {
            LayerMask mask = targetMask | blockMask;
            List<Vector3> points = GetAllBoundPoints(origin, target);
            targetPosition = Vector3.zero;
            int n = 0;

            for (int i = 0; i < points.Count; i++) {
                Vector3 direction = points[i] - origin;
                float distance = direction.magnitude;

                if (distance <= 0.001f)
                    return 0;

                direction /= distance;

                Ray ray = new Ray(origin, direction);

                int hitCount = Physics.SphereCastNonAlloc(ray, sphereRadius, _hitsBuffer, distance, mask);
                int closestIndex = _hitsBuffer.GetClosestHitIndex(hitCount, transform);

                if(closestIndex != -1 &&
                        (_hitsBuffer[closestIndex].transform == target.transform ||
                        _hitsBuffer[closestIndex].transform.IsChildOf(target.transform))) {

                    n++;
                    targetPosition += _hitsBuffer[closestIndex].point;
                }
            }

            if(n > 0) {
                targetPosition /= n;
                targetPosition = (targetPosition + target.bounds.center) / 2;
            }

            return n;
        }

        #endregion

        private void RefreshTargets() {
            _removeBuffer.Clear();
            _targetsBuffer.BufferKeys(targetSighted);

            foreach (var target in _targetsBuffer) {
                if (!target.gameObject.activeInHierarchy) {
                    _removeBuffer.Add(target);
                    continue;
                }

                var info = targetSighted[target];

                if (info.isSighted && Time.time - info.lastSeen > maxSeenMemoryDuration) {
                    info.isSighted = false;

                    targetSighted[target] = info;
                }
            }

            for (int i = 0; i < _removeBuffer.Count; i++) {
                Remove(_removeBuffer[i]);
            }
        }

        private void Add(Transform target, Collider collider) {
            targetSighted[target] = new TargetSightInfo() {
                target = target,
            };

            targets[target] = collider;
            var childColliders = target.GetComponentsInChildren<Collider>();
            foreach (var child in childColliders) {
                childColliderMap[child] = target;
            }

            childTransforms[target] = childColliders;
        }

        private void Remove(Transform target) {
            targetSighted.Remove(target);
            targets.Remove(target);

            if (childTransforms.ContainsKey(target)) {
                foreach (var child in childTransforms[target]) {
                    childColliderMap.Remove(child);
                }

                childTransforms.Remove(target);
            }
        }

        public override void SetEnabled(bool enable) {
            enabled = enable;
        }

        #region Gizmos
#if UNITY_EDITOR

        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(origin, 0.1f);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(leftEye, 0.1f);
            Gizmos.DrawSphere(rightEye, 0.1f);
        }

        private void OnDrawGizmos() {
            if (!debug || go == null)
                return;

            if (useOrigin)
                DrawDebugGizmosFor(origin);
            else {
                DrawDebugGizmosFor(leftEye);
                DrawDebugGizmosFor(rightEye);
            }
        }

        private void DrawDebugGizmosFor(Vector3 eyeOrigin) {
            if (go == null)
                return;

            Collider collider = go.GetComponent<Collider>();
            if (!collider)
                return;

            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(eyeOrigin, 0.1f);

            LayerMask mask = targetMask | blockMask;

            List<Vector3> points = GetAllBoundPoints(eyeOrigin, collider);

            for (int i = 0; i < points.Count; i++) {
                Vector3 direction = points[i] - eyeOrigin;
                float distance = direction.magnitude;

                if (distance <= 0.001f)
                    continue;

                direction /= distance;

                Ray ray = new Ray(eyeOrigin, direction);

                int hitCount = Physics.SphereCastNonAlloc(ray, sphereRadius, _hitsBuffer, distance, mask);
                int closestIndex = _hitsBuffer.GetClosestHitIndex(hitCount, transform);

                bool hitTarget =
                    closestIndex != -1 &&
                    (_hitsBuffer[closestIndex].transform == go.transform ||
                     _hitsBuffer[closestIndex].transform.IsChildOf(go.transform));

                Gizmos.color = hitTarget ? Color.green : Color.gray;

                Gizmos.DrawSphere(points[i], 0.05f);

                // Optional: draw ray line
                Gizmos.color = hitTarget ? Color.green : new Color(1f, 1f, 1f, 0.2f);
                Gizmos.DrawLine(eyeOrigin, eyeOrigin + direction * distance);
            }
        }

#endif
        #endregion

    }
}