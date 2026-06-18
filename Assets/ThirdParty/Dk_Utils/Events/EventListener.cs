using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

namespace Dk_Utils.Events
{
    public class EventListener
    {
        public Dictionary<Type, List<EventListenerData>> eventListeners = new Dictionary<Type, List<EventListenerData>>();
        private readonly List<EventListenerData> _publishQueueBuffer = new List<EventListenerData>();
        private readonly EventListenerDataComparer listenerDataComparer = new EventListenerDataComparer();

        public class EventListenerData
        {
            public object Listener;
            public Action<EventListenerCallbackContext> Callback;
            public Predicate<object> PublisherFilter;
            public Predicate<object> DataFilter;
            public Predicate<HashSet<string>> TagFilter;
            public int Priority;
            public float SubscribeTS;
        }

        public class EventListenerDataComparer : IComparer<EventListenerData> {
            public int Compare(EventListenerData x, EventListenerData y) {
                int priorityCompare = y.Priority.CompareTo(x.Priority); // ascending (lower first)
                if (priorityCompare != 0)
                    return priorityCompare;

                return y.SubscribeTS.CompareTo(x.SubscribeTS); // older first
            }
        }

        public void SubscribeListener(EventListenerParameters parameters) {
            if (!eventListeners.ContainsKey(parameters.EventType)) {
                eventListeners[parameters.EventType] = new List<EventListenerData>();
            }
            var eventListenerData = new EventListenerData {
                Listener = parameters.Sender,
                Callback = parameters.Callback,
                PublisherFilter = parameters.PublisherFilter,
                DataFilter = parameters.DataFilter,
                TagFilter = parameters.TagFilter,
                Priority = parameters.Priority,
                SubscribeTS = Time.time
            };
            eventListeners[parameters.EventType].Add(eventListenerData);
        }

        public void UnsubscribeListener(EventListenerParameters parameters) {
            if (eventListeners.ContainsKey(parameters.EventType)) {
                var eventListenerData = eventListeners[parameters.EventType];

                eventListenerData.RemoveAll(data =>
                    data.Listener == parameters.Sender &&
                    data.Callback == parameters.Callback &&
                    data.PublisherFilter == parameters.PublisherFilter &&
                    data.DataFilter == parameters.DataFilter &&
                    data.Priority == parameters.Priority
                );

                for(int i = 0; i< _publishQueueBuffer.Count; i++) {
                    if (_publishQueueBuffer[i] == null) {
                        continue;
                    }

                    var data = _publishQueueBuffer[i];
                    if(data.Listener == parameters.Sender &&
                        data.Callback == parameters.Callback &&
                        data.PublisherFilter == parameters.PublisherFilter &&
                        data.DataFilter == parameters.DataFilter &&
                        data.Priority == parameters.Priority) {
                        _publishQueueBuffer[i] = null;
                    }
                }

                if (eventListenerData.Count == 0) {
                    eventListeners.Remove(parameters.EventType);
                }
            }
        }

        public void Publish(EventPublishParameters parameters) {

            EventListenerCallbackContext context = new EventListenerCallbackContext(parameters.EventName, parameters.Tags);
            context.Sender = parameters.Sender;
            context.EventData = parameters.EventData;
            context.SetResponseCallback(parameters.ResponseCallback, parameters.ResponseType, parameters.ResponseFilter);

            int startIndex = _publishQueueBuffer.Count;
            int addedCount = GetTargetListeners(startIndex, parameters);
            int endIndex = startIndex + addedCount;

            if(addedCount <= 0) {
                return;
            }

            for (int i = startIndex; i < endIndex; i++) {
                _publishQueueBuffer[i]?.Callback?.Invoke(context);
                if (context.isUsed) {
                    break;
                }
            }

            _publishQueueBuffer.RemoveRange(startIndex, _publishQueueBuffer.Count - startIndex);
        }

        private int GetTargetListeners(int startIndex, EventPublishParameters parameters) {
            int addedCount = 0;

            foreach (var type in eventListeners.Keys) {
                if (type.IsAssignableFrom(parameters.EventType)) {

                    foreach (var eventListenerData in eventListeners[type]) {
                        if (!eventListenerData.TagFilter?.Invoke(parameters.Tags) ?? false) {
                            continue;
                        }

                        if (!eventListenerData.PublisherFilter?.Invoke(parameters.Sender) ?? false) {
                            continue;
                        }


                        if (!eventListenerData.DataFilter?.Invoke(parameters.EventData) ?? false) {
                            continue;
                        }

                        addedCount++;
                        _publishQueueBuffer.Add(eventListenerData);
                    }
                }
            }

            if (addedCount > 0) {
                _publishQueueBuffer.Sort(startIndex, addedCount, listenerDataComparer);
            }

            return addedCount;
        }

        public void Clear() {
            eventListeners.Clear();
        }
    }
}