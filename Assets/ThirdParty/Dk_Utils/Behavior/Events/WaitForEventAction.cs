using Dk_Utils.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.Behavior.Events {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wait For Event", story: "Wait for an event with [Filter] [Tags] on [Channel]", category: "Events", id: "34cb63c00477877af39a20b685873fde")]
    public partial class WaitForEventAction : EventAction {

        public enum FilterCondition {
            All,
            Any
        }
        [SerializeReference] public BlackboardVariable<List<string>> Tags;
        [SerializeReference] public BlackboardVariable<FilterCondition> Filter = new(FilterCondition.All);

        private EventListenerParameters parameters;

        private bool messageReceived = false;

        public WaitForEventAction() {
            parameters = new EventListenerParameters() {
                EventType = typeof(object),
                TagFilter = TagFilter,
                Callback = (e) => {
                    messageReceived = true;
                    AwakeNode(this);
                }
            };
        }

        public bool TagFilter(HashSet<string> tags) {
            switch (Filter.Value) {
                case FilterCondition.All:
                    return Tags.Value.All(tag => tags.Contains(tag));
                case FilterCondition.Any:
                    return Tags.Value.Any(tag => tags.Contains(tag));
            }
            return false;
        }

        protected override Status OnStart() {
            messageReceived = false;
            var status = base.OnStart();
            if (status != Status.Failure) {
                channel.AddListener(parameters);

                return Status.Waiting;
            }
            return Status.Failure;
        }

        protected override Status OnUpdate() {
            return messageReceived ? Status.Success : Status.Waiting;
        }

        protected override void OnEnd() {
            channel?.RemoveListener(parameters);
        }
    }

}