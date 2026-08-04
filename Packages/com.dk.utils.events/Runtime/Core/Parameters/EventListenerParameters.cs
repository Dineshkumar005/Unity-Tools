using System;
using System.Collections.Generic;

namespace Dk_Utils.Events {
    public class EventListenerParameters : EventParameterBase {
        public Type EventType = typeof(object);
        public Action<EventListenerCallbackContext> Callback;
        public Predicate<object> PublisherFilter;
        public Predicate<object> DataFilter;
        public Predicate<HashSet<string>> TagFilter = (tags) => true;
        public int Priority = 0;
    }
}