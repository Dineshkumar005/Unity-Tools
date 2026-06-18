using Dk_Utils.Attributes;
using Dk_Utils.Tools.GameObjectQueries;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Dk_Utils.Tools
{
    [System.Serializable]
    public class TriggerEvent
    {
        [SerializeReference, GenericList]
        public List<GameObjectFilter> filters = new();
        public bool once = false;

        [Header("Trigger Conditions")]
        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        public UnityEvent<GameObject> onEnterEvent = new UnityEvent<GameObject>();
        public UnityEvent<GameObject> onExitEvent = new UnityEvent<GameObject>();
        public UnityEvent<GameObject> onStayEvent = new UnityEvent<GameObject>();

        private GameObject source;

        public void Initialize(GameObject source) {
            this.source = source;
        }


        public bool IsValid(GameObject other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(other, source)) {
                    return false;
                }
            }
            return true;
        }
    }
}