using UnityEngine;
using System.Collections.Generic;
using System;

namespace Dk_Utils.AI.Sensors {
    public abstract class Sensor : MonoBehaviour {

        public Action<Transform> onTargetDetected {  get; set; }

        public abstract IEnumerable<(Transform, float)> GetAvailableTargets();
        public abstract void SetEnabled(bool enable);

        public abstract bool IsTargetAvailable(Transform target, out float distance);
    }

}