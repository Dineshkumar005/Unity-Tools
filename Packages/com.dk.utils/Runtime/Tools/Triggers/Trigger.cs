using Dk_Utils.Attributes;
using Dk_Utils.Tools.GameObjectQueries;
using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools {
    public class Trigger : MonoBehaviour {
        public struct DelayedTriggerInfo {
            public TriggerAction action;
            public GameObject trigger;

            public DelayedTriggerInfo(TriggerAction action, GameObject trigger) {
                this.action = action;
                this.trigger = trigger;
            }
        }

        [SerializeReference, GenericList] private List<GameObjectFilter> globalFilters = new List<GameObjectFilter>();
        //[SerializeField] private List<TriggerEvent> triggerEvents = new List<TriggerEvent>();
        public List<TriggerAction> TriggerActions = new List<TriggerAction>();

        [Header("Advanced")]
        public bool is2D;

        private List<TriggerEvent> competedEvents = new();
        private List<TriggerAction> competedActions = new();

        private Scheduler.WaitForEndOfFrame endOfFrame = new Scheduler.WaitForEndOfFrame();
        private Queue<DelayedTriggerInfo> delayedTriggerQueue = new();
        private Handle delayRoutine;

        private void Awake() {
            //InitializeTriggerEvents();
            InitializeOnTriggerBindings();
            delayRoutine = Scheduler.Start(DelayRoutine());
        }

        /*
                private void InitializeTriggerEvents() {
                    foreach (var trigger in triggerEvents) {
                        trigger.Initialize(gameObject);
                    }
                }
        */

        private void InitializeOnTriggerBindings() {
            foreach (var trigger in TriggerActions) {
                trigger.Initialize(gameObject);
            }
        }


        #region 3D

        private void OnTriggerEnter(Collider other) {
            if (is2D) {
                return;
            }

            OnEnter(other.gameObject);

        }

        private void OnTriggerExit(Collider other) {
            if (is2D) {
                return;
            }

            OnExit(other.gameObject);
        }

        private void OnTriggerStay(Collider other) {
            if (is2D) {
                return;
            }

            OnStay(other.gameObject);
        }

        #endregion

        #region 2D


        private void OnTriggerEnter2D(Collider2D collision) {
            if (!is2D) {
                return;
            }

            OnEnter(collision.gameObject);
        }

        private void OnTriggerStay2D(Collider2D collision) {
            if (!is2D) {
                return;
            }

            OnStay(collision.gameObject);
        }

        private void OnTriggerExit2D(Collider2D collision) {
            if (!is2D) {
                return;
            }

            OnExit(collision.gameObject);
        }


        #endregion

        private void OnEnter(GameObject other) {
            if (IsValid(other)) {
                if (TriggerActions.Count > 0) {
                    foreach (var trigger in TriggerActions) {
                        if (trigger.onEnter) {
                            InvokeTrigger(trigger, other);
                        }
                    }
                }
                /*
                                foreach (TriggerEvent triggerEvent in triggerEvents) {
                                    if (competedEvents.Contains(triggerEvent)) {
                                        continue;
                                    }

                                    if (triggerEvent.onEnter && triggerEvent.IsValid(other)) {
                                        triggerEvent.onEnterEvent?.Invoke(other);

                                        if (triggerEvent.once) {
                                            competedEvents.Add(triggerEvent);
                                        }
                                    }
                                }
                */
            }
        }

        private void OnExit(GameObject other) {
            if (IsValid(other)) {
                if (TriggerActions.Count > 0) {
                    foreach (var trigger in TriggerActions) {
                        if (trigger.onExit) {
                            InvokeTrigger(trigger, other);
                        }
                    }
                }
                /*
                                foreach (TriggerEvent triggerEvent in triggerEvents) {
                                    if (competedEvents.Contains(triggerEvent)) {
                                        continue;
                                    }

                                    if (triggerEvent.onExit && triggerEvent.IsValid(other)) {
                                        triggerEvent.onExitEvent?.Invoke(other);

                                        if (triggerEvent.once) {
                                            competedEvents.Add(triggerEvent);
                                        }
                                    }
                                }
                */
            }
        }

        private void OnStay(GameObject other) {
            if (IsValid(other)) {
                if (TriggerActions.Count > 0) {
                    foreach (var trigger in TriggerActions) {
                        if (trigger.onStay) {
                            InvokeTrigger(trigger, other);
                        }
                    }
                }
                /*
                                foreach (TriggerEvent triggerEvent in triggerEvents) {
                                    if (competedEvents.Contains(triggerEvent)) {
                                        continue;
                                    }

                                    if (triggerEvent.onStay && triggerEvent.IsValid(other)) {
                                        triggerEvent.onStayEvent?.Invoke(other);

                                        if (triggerEvent.once) {
                                            competedEvents.Add(triggerEvent);
                                        }
                                    }
                                }
                */
            }
        }


        private void InvokeTrigger(TriggerAction triggerAction, GameObject target) {
            if (competedActions.Contains(triggerAction)) {
                return;
            }

            if (triggerAction.delayCall) {
                delayedTriggerQueue.Enqueue(new DelayedTriggerInfo(triggerAction, target));
                return;
            }

            if (triggerAction.Execute(target) && triggerAction.once) {
                competedActions.Add(triggerAction);
            }
        }

        private bool IsValid(GameObject other) {
            foreach (var filter in globalFilters) {
                if (!filter.IsValid(other, gameObject)) {
                    return false;
                }
            }
            return true;
        }

        private IEnumerator<Awaiter> DelayRoutine() {
            while (true) {
                yield return endOfFrame;
                while (delayedTriggerQueue.Count > 0) {
                    var triggerInfo = delayedTriggerQueue.Dequeue();
                    if (competedActions.Contains(triggerInfo.action)) {
                        continue;
                    }

                    if (triggerInfo.action.Execute(triggerInfo.trigger) && triggerInfo.action.once) {
                        competedActions.Add(triggerInfo.action);
                    }
                }
            }
        }
    }
}