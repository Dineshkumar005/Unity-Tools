using System;
using System.Collections.Generic;

namespace Dk_Utils.Events {
    public class EventPublishParameters : EventParameterBase {
        public string EventName;
        public Type EventType = typeof(object);
        public object EventData;
        public HashSet<string> Tags;

        public Type ResponseType;

        /// <summary> Parameters: Sender, Response </summary>
        public Action<object, object> ResponseCallback;

        /// <summary> Parameters: Response. Returns: Bool </summary>
        public Func<object, bool> ResponseFilter;
    }

    /*
    [Serializable]
    public class SerializedEventPublishParameters {
        [SerializeField] private string EventName;

        [SerializeField, SelectType]
        private string EventType;

        [SerializeReference, Generic]
        public object EventData;

        [SerializeField] private List<string> Tags;

        [SerializeField, SelectType]
        private string ResponseType;

        [SerializeField]
        private UnityEvent<object, object> ResponseCallback;

        private EventPublishParameters parameters;


        public static implicit operator EventPublishParameters (SerializedEventPublishParameters e) {
            if (e.parameters == null) {
                e.parameters = new EventPublishParameters {
                    EventName = e.EventName,
                    EventData = Type.GetType(e.EventType),
                    Tags = e.Tags.ToHashSet(),
                    ResponseType = Type.GetType(e.ResponseType),
                    ResponseCallback = (sender, obj) => e.ResponseCallback?.Invoke(sender, obj)
                };
            }
            return e.parameters;
        }
    }
    */
}