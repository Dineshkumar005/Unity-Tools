using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.EditorTools;
using Dk_Utils.Quests;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class TriggerAction : ComponentAction
    {
        public bool useColliderAsSource = false;

        [Header("Trigger Settings")]
        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        [SerializeReference, GenericList]
        public List<ITriggerFilter> filters = new List<ITriggerFilter>();

        public bool IsValid(GameObject gameObject, Collider other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }

        public void Execute(GameObject gameObject, Collider other) {
            if (!IsValid(gameObject, other)) {
                return;
            }
            if (useColliderAsSource) {
                base.Execute(other.gameObject, other);
            }
            else {
                Execute(gameObject);
            }
        }
    }
}