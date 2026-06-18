using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {

    public struct AvailableTargetInfo {
        public Transform target;
        public float distance;

        public AvailableTargetInfo(Transform target, float distance) {
            this.target = target;
            this.distance = distance;
        }
    }


    [System.Serializable]
    public class TargetInfo {
        public Transform target;
        public float distance;

        public float detectionStartTime;
        public float lastDetectedTime;
        public bool isValid = true;


        private readonly List<Sensor> _sensors;
        public IReadOnlyList<Sensor> Sensors => _sensors;


        public TargetInfo(Transform target) {
            this.target = target;
            _sensors = new List<Sensor>();

            distance = float.MaxValue;
            lastDetectedTime = -1;
            detectionStartTime = -1;
        }
        public TargetInfo(Transform target, float distance, Sensor sensor) {
            this.target = target;
            this.distance = distance;
            _sensors = new List<Sensor> { sensor };

            lastDetectedTime = sensor == null ? -1 : Time.time;
            detectionStartTime = sensor == null ? -1 : Time.time;
        }

        public void Update(Sensor sensor, float distance) {
            if (sensor == null) return;

            if(_sensors.Count == 0) {
                detectionStartTime = Time.time;
            }

            if (!_sensors.Contains(sensor))
                _sensors.Add(sensor);

            if (this.distance > distance)
                this.distance = distance;

            lastDetectedTime = Time.time;
        }

        public void Remove(Sensor sensor) {
            if (sensor == null) return;

            _sensors.Remove(sensor);
        }

        public override bool Equals(object obj) {
            if(obj is Transform transform) {
                return transform == target;
            }

            return obj is TargetInfo info && target == info.target;
        }

        public override int GetHashCode() {
            return target.GetHashCode();
        }

        public bool CanLock(float timeToLock) {
            return lastDetectedTime - detectionStartTime > timeToLock;
        }
    }
}