using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {
    public class TargetTracker : MonoBehaviour {
        [SerializeReference] public Sensor[] primarySensors;
        //[SerializeReference] public List<Sensor> secondarySensors;

        private TargetInfo targetInfo;
        public float updateInterval = 0.2f;
        public bool checkForTarget = true;


        public Transform target => targetInfo.target;

        public Action<Transform> onTargetChange;
        public Action onTargetLost;

        private float updateTimer = 0;
        private bool targetLocked;

        private readonly Dictionary<Transform, TargetInfo> _availableTargetsInfo = new();

        private void Awake() {
            primarySensors = GetComponentsInChildren<Sensor>();
        }

        private void Update() {

            if (targetLocked) {
                /*
                foreach (var sensor in primarySensors) {
                    if(sensor.IsTargetAvailable(target, out float distance)) {
                        targetInfo.Update(sensor, distance);
                    }
                    else {
                        targetInfo.Remove(sensor);

                        if(targetInfo.Sensors.Count <= 0) {
                            targetInfo = new();
                        }
                    }
                }

                if(target == null) {
                    onTargetLost?.Invoke();


                    onTargetChange?.Invoke(null);
                    targetLocked = false;
                }
                */
                return;
            }

            if (!checkForTarget) {
                return;
            }

            updateTimer -= Time.deltaTime;
            if (updateTimer <= 0) {
                updateTimer = updateInterval;

                if(TryGetClosestTarget(out TargetInfo newTargetInfo) && target != newTargetInfo.target) {
                    targetInfo = newTargetInfo;
                    onTargetChange?.Invoke(newTargetInfo.target);
                }
            }
        }

        public bool IsTargetLocked() {
            return targetLocked;
        }

        public bool IsTargetValid() {
            foreach (var sensor in primarySensors) {
                if (sensor.IsTargetAvailable(target, out float distance)) {
                    targetInfo.Update(sensor, distance);
                }
                else {
                    targetInfo.Remove(sensor);

                    if (targetInfo.Sensors.Count <= 0) {
                        return false;
                    }
                }
            }

            return true;
        }

        public bool TryGetClosestTarget(out Transform target) {
            float closestDistance = float.MaxValue;
            target = null;

            var availableTargetsInfo = GetAvailableTargetsInfo();

            foreach (var availableTargetInfo in availableTargetsInfo) {
                if(availableTargetInfo.distance < closestDistance) {
                    closestDistance = availableTargetInfo.distance;
                    target = availableTargetInfo.target;
                }
            }

            return target != null;
        }

        public bool TryGetClosestTarget(out TargetInfo info) {
            float closestDistance = float.MaxValue;
            info = new();

            var availableTargetsInfo = GetAvailableTargetsInfo();

            foreach (var availableTargetInfo in availableTargetsInfo) {
                if(availableTargetInfo.distance < closestDistance) {
                    closestDistance = availableTargetInfo.distance;
                    info = availableTargetInfo;
                }
            }

            return info.target != null;
        }

        protected virtual List<TargetInfo> GetAvailableTargetsInfo() {
            _availableTargetsInfo.Clear();

            foreach (var sensor in primarySensors) {
                foreach (var (target, distance) in sensor.GetAvailableTargets()) {
                    if (_availableTargetsInfo.TryGetValue(target, out var targetInfo)) {
                        targetInfo.Update(sensor, distance);
                    }
                    else {
                        targetInfo = new TargetInfo(target, distance, sensor);
                        _availableTargetsInfo[target] = targetInfo;
                    }
                }
            }

            return _availableTargetsInfo.Values.ToList();
        }

        public void SetCheckForTargets(bool checkForTarget) {
            this.checkForTarget = checkForTarget;

            foreach (var sensor in primarySensors) {
                sensor.SetEnabled(checkForTarget);
            }
        }

        public bool LockTarget(Transform target) {
            if (target == null) {
                return false;
            }

            if(targetInfo.target != target) {
                var newTargetInfo = new TargetInfo() {
                    target = target,
                };

                foreach (var sensor in primarySensors) {
                    if (sensor.IsTargetAvailable(target, out float distance)) {
                        newTargetInfo.Update(sensor, distance);
                        break;
                    }
                }

                if(newTargetInfo.Sensors.Count < 0) {
                    targetLocked = false;
                    updateTimer = 0;
                    return false;
                }

                targetInfo = newTargetInfo;
            }
            else {
                foreach (var sensor in primarySensors) {
                    if (sensor.IsTargetAvailable(target, out float distance)) {
                        targetInfo.Update(sensor, distance);
                    }
                    else {
                        targetInfo.Remove(sensor);
                    }
                }
            }

            

            if(targetInfo.Sensors.Count <= 0) {
                return false;
            }

            targetLocked = true;
            updateTimer = 0;
            return true;
        }

        public bool UnlockTarget() {
            targetLocked = false;
            targetInfo = new();
            updateTimer = 0;

            if (TryGetClosestTarget(out TargetInfo newTargetInfo) && target != newTargetInfo.target) {
                targetInfo = newTargetInfo;
                onTargetChange?.Invoke(newTargetInfo.target);
            }

            return true;
        }

        private void OnEnable() {
            if (primarySensors != null) {
                foreach (var sensor in primarySensors) {
                    sensor.gameObject.SetActive(true);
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
    }
}