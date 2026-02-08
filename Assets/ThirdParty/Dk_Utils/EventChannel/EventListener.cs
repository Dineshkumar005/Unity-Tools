using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

namespace Dk_Utils.Events
{
    public class EventListener
    {
        public Dictionary<Type, List<EventListenerData>> _eventListeners = new Dictionary<Type, List<EventListenerData>>();

        public class EventListenerData
        {
            public object Listener;
            public Action<EventListenerCallbackContext> Callback;
            public Predicate<object> PublisherFilter;
            public Predicate<object> DataFilter;
            public Predicate<HashSet<string>> TagFilter;
        }

        public void SubscribeListener(EventListenerParameters parameters) {
            if (!_eventListeners.ContainsKey(parameters.EventType)) {
                _eventListeners[parameters.EventType] = new List<EventListenerData>();
            }
            var eventListenerData = new EventListenerData {
                Listener = parameters.Sender,
                Callback = parameters.Callback,
                PublisherFilter = parameters.PublisherFilter,
                DataFilter = parameters.DataFilter,
                TagFilter = parameters.TagFilter
            };
            _eventListeners[parameters.EventType].Add(eventListenerData);
        }

        public void UnsubscribeListener(EventListenerParameters parameters) {
            if (_eventListeners.ContainsKey(parameters.EventType)) {
                var eventListenerData = _eventListeners[parameters.EventType];

                eventListenerData.RemoveAll(data =>
                    data.Listener == parameters.Sender &&
                    data.Callback == parameters.Callback &&
                    data.PublisherFilter == parameters.PublisherFilter &&
                    data.DataFilter == parameters.DataFilter
                );

                if (eventListenerData.Count == 0) {
                    _eventListeners.Remove(parameters.EventType);
                }
            }
        }

        public void Publish(EventPublishParameters parameters) {

            EventListenerCallbackContext context = new EventListenerCallbackContext(parameters.EventName);
            context.Sender = parameters.Sender;
            context.EventData = parameters.EventData;
            context.SetResponseCallback(parameters.ResponseCallback, parameters.ResponseType, parameters.ResponseFilter);


            foreach (var type in _eventListeners.Keys.ToList()) {
                if (type.IsAssignableFrom(parameters.EventType)) {

                    foreach (var eventListenerData in _eventListeners[type].ToList()) {
                        if (!eventListenerData.TagFilter?.Invoke(parameters.Tags) ?? true) {
                            continue;
                        }

                        if (eventListenerData.PublisherFilter != null && !eventListenerData.PublisherFilter(parameters.Sender)) {
                            continue;
                        }


                        if (eventListenerData.DataFilter != null && !eventListenerData.DataFilter(parameters.EventData)) {
                            continue;
                        }

                        eventListenerData.Callback?.Invoke(context);

                        if (context.isUsed) {
                            break;
                        }
                    }
                }
            }
        }

        public void Clear() {
            _eventListeners.Clear();
        }
    }
}