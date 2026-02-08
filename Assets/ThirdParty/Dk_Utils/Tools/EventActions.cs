using Dk_Utils.EditorTool;
using Dk_Utils.Events;
using Dk_Utils.UnityTools;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.Tools {

    public class EventActions : MonoBehaviour {

        [System.Serializable]
        public class EventAction {
            public enum EventActionMode {
                Name,
                Tags
            }

            public EventChannelReference channelRef;
            public EventActionMode mode;

            [ShowIf(nameof(mode), EventActionMode.Tags)]
            public List<string> tags = new List<string>();

            [ShowIf(nameof(mode), EventActionMode.Tags)]
            public bool matchAllTags = true;

            [ShowIf(nameof(mode), EventActionMode.Name)]
            public string eventName = string.Empty;

            public List<ComponentAction> actions = new List<ComponentAction>();
            private EventListenerParameters listenerParameters;

            private GameObject gameObject;

            public void Enable(GameObject gameObject) {

                if (!channelRef.isValid) {
                    channelRef.Initialize(gameObject);

                    if (!channelRef.isValid) {
                        return;
                    }
                }

                if(listenerParameters == null) {
                    listenerParameters = new EventListenerParameters() {
                        Callback = Run,
                        TagFilter = FilterTags,
                    };
                }

                this.gameObject = gameObject;
            }

            public void Disable() {
                if (!channelRef.isValid) {
                    return;
                }

                if (listenerParameters == null) {
                    return;
                }

                channelRef.RemoveListener(listenerParameters);
                this.gameObject = null;
            }

            private bool FilterTags(HashSet<string> eventTags) {
                if(mode != EventActionMode.Tags) {
                    return true;
                }

                foreach (var tag in tags) {
                    if (eventTags.Contains(tag)) {

                        if (!matchAllTags) {
                            return true;
                        }
                    }
                    else if (matchAllTags) {
                        return false;
                    }
                }

                return true;
            }

            private void Run(EventListenerCallbackContext callbackContext) {
                if (mode == EventActionMode.Name) {
                    if (callbackContext.EventName != eventName) {
                        return;
                    }
                }

                foreach (var action in actions) {
                    action.Execute(gameObject);
                }
            }
        }

        public List<EventAction> eventActions = new List<EventAction>();
        private bool isInitialized = false;

        private void Start() {
            isInitialized = true;
            EnableActions();
        }

        public void EnableActions() {
            foreach (var action in eventActions) {
                action.Enable(gameObject);
            }
        }

        public void DisableActions() {
            foreach (var action in eventActions) {
                action.Disable();
            }
        }

        private void OnEnable() {
            if (isInitialized) {
                EnableActions();
            }
        }

        private void OnDisable() {
            if (isInitialized) {
                DisableActions();
            }
        }
    }
}