using Dk_Utils.Extensions;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.UI.Image;

namespace Dk_Utils.AI.Sensors {

    public class NearbySense : Sensor {

        public Vector3 offset;
        public float updateInterval = 0.2f;

        private Dictionary<Transform, Collider> targets = new();
        private Dictionary<Transform, bool> targetAvailable = new();

        private static readonly List<Transform> _targetsBuffer = new();
        private static readonly List<Transform> _removeBuffer = new();
        private static readonly List<AvailableTargetInfo> _availableTargetsBuffer = new();

        private float timer;
        private Collider collider;

        private Vector3 origin =>
            transform.right * offset.x +
            Vector3.up * offset.y +
            transform.forward * offset.z +
            transform.position;

        public float maxDistance {
            get {
                return collider.bounds.max.FlatMagnitude() / 2f;
            }
        }

        private void Awake() {
            collider = GetComponent<Collider>();
        }

        private void OnTriggerEnter(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) == 0)
                return;

            if (!targets.ContainsKey(other.transform)) {
                targets[other.transform] = other;
                targetAvailable[other.transform] = false;
                onTargetDetected?.Invoke(other.transform);
            }
        }

        private void OnTriggerExit(Collider other) {
            if ((targetMask.value & (1 << other.gameObject.layer)) == 0)
                return;

            targets.Remove(other.transform);
            targetAvailable.Remove(other.transform);
        }

        private void Update() {
            timer -= Time.deltaTime;
            if (timer > 0) return;
            timer = updateInterval;

            RefreshTargets();

            _targetsBuffer.BufferKeys(targetAvailable);

            for (int i = 0; i < _targetsBuffer.Count; i++) {
                var t = _targetsBuffer[i];
                if (!targetAvailable[t] && IsTargetAvailable(t, out _))
                    targetAvailable[t] = true;
            }
        }

        public override List<AvailableTargetInfo> GetAvailableTargets() {
            _targetsBuffer.BufferKeys(targetAvailable);

            _availableTargetsBuffer.Clear();

            for (int i = 0; i < _targetsBuffer.Count; i++) {
                var t = _targetsBuffer[i];
                if (IsTargetAvailable(t, out float distance))
                    _availableTargetsBuffer.Add(new AvailableTargetInfo(t, distance));
            }

            return _availableTargetsBuffer;
        }

        public override bool IsTargetAvailable(Transform target, out float distance) {
            if (!targets.TryGetValue(target, out var collider)) {
                distance = -1;
                return false;
            }

            if (targetAvailable[target]) {
                distance = Vector3.Distance(origin, collider.ClosestPoint(origin));
                return true;
            }

            if (HasLineOfSight(collider)) {
                distance = Vector3.Distance(origin, collider.ClosestPoint(origin));
                return true;
            }

            distance = -1;
            return false;
        }

        public override bool HasLineOfSight(Collider target) {
            Vector3 dir = (target.bounds.center - origin).normalized;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, targetMask | blockMask)) {
                return hit.transform.root == target.transform.root;
            }

            return false;
        }

        public override int GetTargetPosition(Collider target, out Vector3 position) {
            Vector3 dir = (target.bounds.center - origin).normalized;
            float dist = Vector3.Distance(origin, target.bounds.center);
            position = Vector3.zero;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, dist, targetMask | blockMask)) {
                if(hit.collider == target || hit.collider.transform.IsChildOf(target.transform)) {
                    position = hit.point;
                    return 1;
                }
            }

            return 0;
        }


        private void RefreshTargets() {
            _removeBuffer.Clear();

            foreach (var kv in targets) {
                if (kv.Key == null || !kv.Key.gameObject.activeSelf)
                    _removeBuffer.Add(kv.Key);
            }

            for (int i = 0; i < _removeBuffer.Count; i++) {
                var t = _removeBuffer[i];
                targets.Remove(t);
                targetAvailable.Remove(t);
            }
        }

        public override void SetEnabled(bool enable) {
            enabled = enable;
        }

        private void OnDrawGizmosSelected() {
            Gizmos.DrawSphere(origin, 0.1f);

        }
    }
}