using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Events
{
    public class EventServiceProviderParameters : EventParameterBase
    {
        public Func<object, object> Callback;
        public Predicate<object> Filter;
        public Type ServiceType;
        public HashSet<string> Tags;
    }
}