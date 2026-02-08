using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Events
{
    public class EventService
    {
        public class EventServiceProviderData
        {
            public object Provider;
            public Type ServiceType;
            public Func<object, object> Callback;
        }

        public Dictionary<Type, List<EventServiceProviderData>> _eventProviders = new Dictionary<Type, List<EventServiceProviderData>>();

        public void RegisterServiceProvider(EventServiceProviderParameters parameters) {
            if (!_eventProviders.ContainsKey(parameters.ServiceType)) {
                _eventProviders[parameters.ServiceType] = new List<EventServiceProviderData>();
            }
            var eventServiceProviderData = new EventServiceProviderData {
                Provider = parameters.Sender,
                ServiceType = parameters.ServiceType,
                Callback = parameters.Callback
            };
            _eventProviders[parameters.ServiceType].Add(eventServiceProviderData);
        }

        public void UnregisterServiceProvider(EventServiceProviderParameters parameters) {
            if (_eventProviders.ContainsKey(parameters.ServiceType)) {
                var eventServiceProviderData = _eventProviders[parameters.ServiceType];

                eventServiceProviderData.RemoveAll(data =>
                    data.Provider == parameters.Sender &&
                    data.ServiceType == parameters.ServiceType &&
                    data.Callback == parameters.Callback);

                if (eventServiceProviderData.Count == 0) {
                    _eventProviders.Remove(parameters.ServiceType);
                }
            }
        }

        public EventServiceCallbackContext RequestServiceProvider(EventServiceRequestParameters parameters) {
            EventServiceCallbackContext context = new EventServiceCallbackContext("Service provider request.");

            foreach (var type in _eventProviders.Keys) {
                if (type.IsAssignableFrom(parameters.ServiceType)) {
                    foreach (var eventServiceProviderData in _eventProviders[type]) {

                        if (parameters.PublisherFilter == null || parameters.PublisherFilter(eventServiceProviderData.Provider)) {
                            var eventData = eventServiceProviderData.Callback?.Invoke(parameters.Parameter);

                            if (parameters.DataFilter != null && !parameters.DataFilter(eventData)) {
                                continue;
                            }

                            context.eventData.Add(new EventServiceCallbackContext.DataInfo {
                                Sender = eventServiceProviderData.Provider,
                                EventData = eventData
                            });
                        }
                    }
                }
            }

            return context;
        }

        public void Clear() {
            _eventProviders.Clear();
        }
    }
}