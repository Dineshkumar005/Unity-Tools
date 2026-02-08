using Dk_Utils.EditorTools;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class TriggerEvent
    {

        [SerializeReference, GenericList]
        public List<ITriggerFilter> filters = new List<ITriggerFilter>();

        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        public UnityEvent<Collider> onEnterEvent = new UnityEvent<Collider>();
        public UnityEvent<Collider> onExitEvent = new UnityEvent<Collider>();
        public UnityEvent<Collider> onStayEvent = new UnityEvent<Collider>();


        public bool IsValid(GameObject gameObject, Collider other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }
    }
}