using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;
using System.Linq;
using Dk_Utils.EditorTools;

namespace Dk_Utils.UnityTools
{
    public class Trigger2D : MonoBehaviour
    {
        [SerializeReference] private List<ITriggerFilter2D> globalFilters = new List<ITriggerFilter2D>();
        [SerializeField] private List<TriggerEvent2D> triggerEvents = new List<TriggerEvent2D>();
        public List<TriggerAction2D> onTriggerBindings = new List<TriggerAction2D>();

        private void OnTriggerEnter2D(Collider2D other) {
            if (IsValid(gameObject, other)) {
                if (onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if(trigger.onEnter && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other);
                        }
                    }
                }

                foreach(TriggerEvent2D triggerEvent in triggerEvents) {
                    if(triggerEvent.onEnter && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onEnterEvent?.Invoke(other);
                    }
                }
            }

        }

        private void OnTriggerExit2D(Collider2D other) {
            if (IsValid(gameObject, other)) {
                if(onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if(trigger.onExit && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other); 
                        }
                    }
                }

                foreach(TriggerEvent2D triggerEvent in triggerEvents) {
                    if(triggerEvent.onExit && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onExitEvent?.Invoke(other);
                    }
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other) {
            if (IsValid(gameObject, other)) {
                if (onTriggerBindings.Count > 0) {
                    foreach (var trigger in onTriggerBindings) {
                        if (trigger.onStay && trigger.IsValid(gameObject, other)) {
                            trigger.Execute(gameObject, other);
                        }
                    }
                }

                foreach(TriggerEvent2D triggerEvent in triggerEvents) {
                    if(triggerEvent.onStay && triggerEvent.IsValid(gameObject, other)) {
                        triggerEvent.onStayEvent?.Invoke(other);
                    }
                }
            }
        }

        private bool IsValid(GameObject gameObject, Collider2D other) {
            foreach (var filter in globalFilters) {
                if (!filter.IsValid(gameObject, other)) {
                    return false;
                }
            }
            return true;
        }
    }
}