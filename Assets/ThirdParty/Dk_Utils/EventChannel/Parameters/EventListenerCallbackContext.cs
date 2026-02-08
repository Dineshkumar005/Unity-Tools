using UnityEngine;
using System;
using System.Collections.Generic;

namespace Dk_Utils.Events
{
    public class EventListenerCallbackContext
    {
        public string EventName { get; private set; }

        public EventListenerCallbackContext(string eventName) {
            this.EventName = eventName;
        }

        public bool isUsed { get; private set; } = false;

        public void Use() {
            isUsed = true;
        }

        public object Sender;
        public object EventData;

        protected Action<object, object> responseCallback;
        protected Type responseType;
        protected Func<object, bool> responseFilter;

        public bool IsEmpty() {
            return EventData == null;
        }

        public void Respond(object sender, object response) {
            if (responseType == null) {
                responseCallback?.Invoke(sender, response);
                return;
            }

            if (responseType.IsAssignableFrom(response.GetType())) {
                if (responseFilter != null && !responseFilter(response)) {
                    return;
                }

                responseCallback?.Invoke(sender, response);
            }
        }

        internal void SetResponseCallback(Action<object, object> callback, Type type, Func<object, bool> filter = null) {
            responseCallback = callback;
            responseType = type;
            responseFilter = filter;
        }
    }
}