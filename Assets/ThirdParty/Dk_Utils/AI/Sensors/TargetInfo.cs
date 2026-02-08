using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.AI.Sensors {

    [System.Serializable]
    public struct TargetInfo {
        public Transform target;
        public float distance;

        private readonly List<Sensor> _sensors;
        public IReadOnlyList<Sensor> Sensors => _sensors;


        public TargetInfo(Transform target, float distance, Sensor sensor) {
            this.target = target;
            this.distance = distance;
            _sensors = new List<Sensor> { sensor };
        }

        public void Update(Sensor sensor, float distance) {
            if (sensor == null) return;

            if (!_sensors.Contains(sensor))
                _sensors.Add(sensor);

            if (this.distance > distance)
                this.distance = distance;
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
    }
}