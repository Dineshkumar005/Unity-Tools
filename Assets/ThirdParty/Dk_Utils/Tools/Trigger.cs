using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;
using System.Linq;
using Dk_Utils.EditorTools;

namespace Dk_Utils.UnityTools
{
    public class Trigger : MonoBehaviour
    {
        [SerializeReference, GenericList] private List<ITriggerFilter> globalFilters = new List<ITriggerFilter>();
        [SerializeField] private List<TriggerEvent> triggerEvents = new List<TriggerEvent>();
        public List<TriggerAction> onTriggerBindings = new List<TriggerAction>();

        private void OnTriggerEnter(Collider other) {
            if (IsValid(gameObject, other)) {
                if (onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if(trigger.onEnter && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other);
                        }
                    }
                }

                foreach(TriggerEvent triggerEvent in triggerEvents) {
                    if(triggerEvent.onEnter && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onEnterEvent?.Invoke(other);
                    }
                }
            }

        }

        private void OnTriggerExit(Collider other) {
            if (IsValid(gameObject, other)) {
                if(onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if(trigger.onExit && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other); 
                        }
                    }
                }

                foreach(TriggerEvent triggerEvent in triggerEvents) {
                    if(triggerEvent.onExit && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onExitEvent?.Invoke(other);
                    }
                }
            }
        }

        private void OnTriggerStay(Collider other) {
            if (IsValid(gameObject, other)) {
                if (onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if (trigger.onStay && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other);
                        }
                    }
                }

                foreach(TriggerEvent triggerEvent in triggerEvents) {
                    if(triggerEvent.onStay && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onStayEvent?.Invoke(other);
                    }
                }
            }
        }

        private bool IsValid(GameObject gameObject, Collider other) {
            foreach (var filter in globalFilters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }
    }
}