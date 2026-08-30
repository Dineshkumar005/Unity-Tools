using UnityEngine;

namespace Dk_Utils.AI.Sensors {
    public abstract class TargetValidator {
        public abstract bool IsValid(GameObject target);

        public virtual void Reset() { }
    }
}
