using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class TriggerEvent2D
    {

        [SerializeReference]
        public List<ITriggerFilter2D> filters = new List<ITriggerFilter2D>();

        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        public UnityEvent<Collider2D> onEnterEvent = new UnityEvent<Collider2D>();
        public UnityEvent<Collider2D> onExitEvent = new UnityEvent<Collider2D>();
        public UnityEvent<Collider2D> onStayEvent = new UnityEvent<Collider2D>();


        public bool IsValid(GameObject gameObject, Collider2D other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }
    }
}