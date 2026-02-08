using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class TriggerAction2D : ComponentAction
    {
        public string name;
        public bool useColliderAsSource = false;
        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        [SerializeReference]
        public List<ITriggerFilter2D> filters = new List<ITriggerFilter2D>();

        public bool IsValid(GameObject gameObject, Collider2D other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }

        public void Execute(GameObject gameObject, Collider2D other) {
            if (!IsValid(gameObject, other)) {
                return;
            }
            if (useColliderAsSource) {
                base.Execute(other.gameObject, other);
            }
            else {
                base.Execute(gameObject, other);
            }
        }
    }
}