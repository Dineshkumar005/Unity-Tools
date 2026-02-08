using Dk_Utils.Events;
using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.Behavior.Events {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wait For Message", story: "Wait for [Message] on [Channel]", category: "Action", id: "8604aba5896ed15b6102326dbb00f616")]
    public partial class WaitForMessageAction : EventAction {
        [SerializeReference] public BlackboardVariable<string> Message;

        private EventListenerParameters parameters;

        private bool messageReceived = false;

        public WaitForMessageAction() {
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
            return tags.Contains(Message.Value);
        }

        protected override Status OnStart() {
            var status = base.OnStart();
            if (status == Status.Failure) {
                return Status.Failure;
            }

            messageReceived = false;
            channel.AddListener(parameters);
            return Status.Waiting;
        }
        protected override Status OnUpdate() {
            return messageReceived ? Status.Success : Status.Waiting;
        }

        protected override void OnEnd() {
            channel?.RemoveListener(parameters);
        }
    }

}