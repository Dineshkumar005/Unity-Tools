using System;
using System.Collections.Generic;

namespace Dk_Utils.Events {
    public class EventServiceProviderParameters : EventParameterBase {
        public Func<object, object> Callback;
        public Predicate<object> Filter;
        public Type ServiceType;
        public HashSet<string> Tags;
    }
}