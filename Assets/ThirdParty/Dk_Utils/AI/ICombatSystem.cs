using Dk_Utils.UnityTools;
using UnityEngine;

namespace Dk_Utils.AI {
    public interface ICombatSystem : IInterruptable {
        public bool isAttacking { get; }

        public void Attack(Transform target = null);
    }
}