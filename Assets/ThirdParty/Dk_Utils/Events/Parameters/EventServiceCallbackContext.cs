using UnityEngine;
using System;
using System.Collections.Generic;

namespace Dk_Utils.Events
{
    public class EventServiceCallbackContext
    {
        public string EventName { get; private set; }

        public EventServiceCallbackContext(string eventName) {
            this.EventName = eventName;
        }

        public class DataInfo
        {
            public object Sender;
            public object EventData;
        }
        public bool isUsed { get; private set; } = false;

        public void Use() {
            isUsed = true;
        }

        public List<DataInfo> eventData = new List<DataInfo>();

        public bool TryGetValue<T>(int index, out T data) {
            if (index < 0 || index >= eventData.Count) {
                data = default(T);
                return false;
            }

            if (eventData[index].EventData is T typedData) {
                data = typedData;
                return true;
            }
            else {
                data = default(T);
                return false;
            }
        }

        public bool IsEmpty() {
            return eventData.Count == 0;
        }
    }
}