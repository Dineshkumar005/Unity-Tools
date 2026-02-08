using System;
using UnityEngine;

namespace Dk_Utils.Events
{
    public class EventServiceRequestParameters : EventParameterBase
    {
        public object Parameter;
        public Predicate<object> PublisherFilter;
        public Predicate<object> DataFilter;
        public Type ServiceType;

    }
}