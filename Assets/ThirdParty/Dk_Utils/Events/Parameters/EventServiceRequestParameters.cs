using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Events
{
    public class EventServiceRequestParameters : EventParameterBase
    {
        public object Parameter;
        public Predicate<object> PublisherFilter;
        public Predicate<object> DataFilter;
        public Predicate<HashSet<string>> TagFilter;
        public Type ServiceType;

    }
}