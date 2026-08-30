using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {
    public class TargetTracker : MonoBehaviour {

        #region fields

        [SerializeReference] public Sensor[] primarySensors;
        //[SerializeReference] public List<Sensor> secondarySensors;

        private List<TargetValidator> validators = new List<TargetValidator>();

        private TargetInfo targetInfo;
        public float updateInterval = 0.2f;
        public bool checkForTarget = true;

        [Header("Timing Settings")]
        public float timeToLock = 0.5f;
        public float searchDuration = 5.0f;

        public Transform target => targetInfo?.target;

        public Action<Transform> onTargetChange;
        public Action onTargetLost;

        private float updateTimer = 0;
        private bool targetLocked;

        private readonly Dictionary<Transform, TargetInfo> trackedTargets = new();
        private readonly List<Transform> _availableTargetInfoBuffer = new();

        #endregion

        #region setup

        private void Awake() {
            primarySensors = GetComponentsInChildren<Sensor>(true);
        }


        private void OnEnable() {
            if (primarySensors != null) {
                foreach (var sensor in primarySensors) {
                    sensor.gameObject.SetActive(true);
                }

                foreach (var validator in validators) {
                    validator.Reset();
                }
            }
        }

        private void OnDisable() {
            if (primarySensors != null) {
                foreach (var sensor in primarySensors) {
                    sensor.gameObject.SetActive(false);
                }
            }
        }

        #endregion

        #region Update

        private void Update() {
            ValidateLockedTarget();
            RefreshCurrentTarget();
        }

        private void RefreshCurrentTarget() {
            if (!checkForTarget) {
                return;
            }

            updateTimer -= Time.deltaTime;
            if (updateTimer > 0) {
                return;
            }

            updateTimer = updateInterval;
            RefreshAvailableTargets();

            if (TryGetClosestTargetInfo(out TargetInfo newTargetInfo) && target != newTargetInfo.target) {
                targetInfo = newTargetInfo;
                onTargetChange?.Invoke(newTargetInfo.target);
            }
        }

        private void ValidateLockedTarget() {
            if (targetLocked) {
                if (!ValidateCurrentTarget()) {
                    targetLocked = false;
                    targetInfo = null;
                    onTargetLost?.Invoke();
                    onTargetChange?.Invoke(null);
                }
            }
        }


        protected void RefreshAvailableTargets() {
            //_availableTargetsInfo.Clear();

            _availableTargetInfoBuffer.BufferKeys(trackedTargets);

            foreach (var sensor in primarySensors) {
                foreach (var availableTargetInfo in sensor.GetAvailableTargets()) {
                    if (!PassesValidators(availableTargetInfo.target.gameObject)) {
                        continue;
                    }

                    if (trackedTargets.TryGetValue(availableTargetInfo.target, out var targetInfo)) {
                        targetInfo.Update(sensor, availableTargetInfo.distance);
                        _availableTargetInfoBuffer.Remove(availableTargetInfo.target);
                    }
                    else {
                        targetInfo = new TargetInfo(availableTargetInfo.target, availableTargetInfo.distance, sensor);
                        trackedTargets[availableTargetInfo.target] = targetInfo;
                    }
                }
            }

            foreach (var transform in _availableTargetInfoBuffer) {
                trackedTargets.Remove(transform);
            }
        }


        #endregion

        #region Utils

        public bool HasLineOfSight(Transform target) {
            if (target.TryGetComponent(out Collider collider)) {
                foreach (var sensor in primarySensors) {
                    if (sensor.HasLineOfSight(collider)) {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool HasLineOfSight(Collider target) {
            if (target == null) return false;

            foreach (var sensor in primarySensors) {
                if (sensor.HasLineOfSight(target)) {
                    return true;
                }
            }

            return false;
        }

        private bool ValidateCurrentTarget() {
            if (target == null || !target.gameObject.activeInHierarchy) {
                return false;
            }

            if (!PassesValidators(target.gameObject)) {
                return false;
            }

            foreach (var sensor in primarySensors) {
                if (sensor.IsTargetAvailable(target, out float distance)) {
                    targetInfo.Update(sensor, distance);
                }
                else {
                    targetInfo.Remove(sensor);

                    //if (targetInfo.Sensors.Count <= 0) {
                    //    return false;
                    //}
                }

                if (targetInfo.Sensors.Count <= 0) {
                    if (Time.time - targetInfo.lastDetectedTime > searchDuration) {
                        targetInfo = null;
                        return false;
                    }
                }
            }

            return true;
        }

        public bool TryGetClosestTargetTransform(out Transform target) {
            float closestDistance = float.MaxValue;
            target = null;

            foreach (var targetInfo in trackedTargets.Values) {
                if (targetInfo.distance < closestDistance) {
                    closestDistance = targetInfo.distance;
                    target = targetInfo.target;
                }
            }

            return target != null;
        }

        public bool TryGetClosestTargetInfo(out TargetInfo info) {
            float closestDistance = float.MaxValue;
            info = null;


            foreach (var targetInfo in trackedTargets.Values) {
                if (!targetInfo.CanLock(timeToLock)) {
                    continue;
                }

                if (targetInfo.distance < closestDistance) {
                    closestDistance = targetInfo.distance;
                    info = targetInfo;
                }
            }

            return info?.target != null;
        }


        public bool TryGetTargetPosition(Transform target, out Vector3 position) {
            position = Vector3.zero;
            int n = 0;
            if (target.TryGetComponent(out Collider collider)) {

                foreach (var sensor in primarySensors) {
                    int c = sensor.GetTargetPosition(collider, out var targetPosition);
                    if (n < c) {
                        position = targetPosition;
                        n = c;
                    }
                }

                if (n > 0) {
                    return true;
                }
            }

            return false;
        }


        #endregion

        #region Taget Lock/Unlock

        public bool IsTargetLocked() {
            return targetLocked;
        }


        public void SetScanningEnabled(bool checkForTarget) {
            this.checkForTarget = checkForTarget;

            foreach (var sensor in primarySensors) {
                sensor.SetEnabled(checkForTarget);
            }
        }

        public bool LockTarget(Transform target) {
            if (target == null) {
                return false;
            }

            if (targetInfo?.target == target) {
                targetLocked = true;
                updateTimer = 0;
                return true;
            }

            foreach (var validator in validators) {
                if (!validator.IsValid(target.gameObject)) {
                    return false;
                }
            }

            TargetInfo newTargetInfo = null;

            if (trackedTargets.TryGetValue(target, out newTargetInfo)) {
                targetInfo = newTargetInfo;
            }
            else {
                newTargetInfo = new TargetInfo(target);
                foreach (var sensor in primarySensors) {
                    if (sensor.IsTargetAvailable(target, out float distance)) {
                        newTargetInfo.Update(sensor, distance);

                        targetInfo = newTargetInfo;
                        break;
                    }
                }
            }

            if (targetInfo == null) {
                return false;
            }

            targetLocked = true;
            updateTimer = 0;
            return true;
        }

        public bool UnlockTarget() {
            targetLocked = false;
            updateTimer = 0;

            if (TryGetClosestTargetInfo(out TargetInfo newTargetInfo) && target != newTargetInfo.target) {
                targetInfo = newTargetInfo;
                onTargetChange?.Invoke(newTargetInfo.target);
            }
            else {
                targetInfo = null;
            }

            return true;
        }

        #endregion

        #region Validators

        public void AddValidator(TargetValidator validator) {
            if (validator == null || validators.Contains(validator)) return;
            validators.Add(validator);
        }

        private bool PassesValidators(GameObject target) {
            foreach (var validator in validators) {
                if (!validator.IsValid(target)) {
                    return false;
                }
            }
            return true;
        }

        public void RemoveValidator(TargetValidator validator) {
            validators.Remove(validator);
        }

        #endregion
    }
}