using UnityEngine;
using System;
using System.Collections.Generic;

namespace Dk_Utils.Events
{
    public class EventListenerCallbackContext
    {
        private HashSet<string> tags;

        public string EventName { get; private set; }
        

        public bool HasTags(params string[] tags) {
            if(this.tags == null || this.tags.Count == 0 || tags.Length == 0) {
                return false;
            }

            foreach (string tag in tags) {
                if (!this.tags.Contains(tag)) {
                    return false;
                }
            }

            return true;
        }

        public EventListenerCallbackContext(string eventName, HashSet<string> tags) {
            this.EventName = eventName;
            this.tags = tags;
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