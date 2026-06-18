using UnityEngine;
using System.Collections.Generic;
using System;

namespace Dk_Utils.AI.Sensors {
    public abstract class Sensor : MonoBehaviour {

        public LayerMask targetMask;
        public LayerMask blockMask;

        public Action<Transform> onTargetDetected {  get; set; }

        public abstract List<AvailableTargetInfo> GetAvailableTargets();
        public abstract void SetEnabled(bool enable);

        public abstract bool IsTargetAvailable(Transform target, out float distance);
        
        public abstract bool HasLineOfSight(Collider target);

        public abstract int GetTargetPosition(Collider target, out Vector3 position);
    }

}