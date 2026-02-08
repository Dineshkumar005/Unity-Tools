using Dk_Utils.Events;
using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;


namespace Dk_Utils.Behavior.Events {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Sent Message", story: "Sent [Message] on [Channel]", category: "Action", id: "62859084ade47b5e4cf93c852238ecc0")]
    public partial class SentMessageAction : EventAction {
        [SerializeReference] public BlackboardVariable<string> Message;

        private EventPublishParameters parameters;
        public SentMessageAction() {
            parameters = new EventPublishParameters() {
                EventType = typeof(object),
            };
        }

        protected override Status OnStart() {
            var status = base.OnStart();

            if (status != Status.Failure) {
                Publish();
                return Status.Success;
            }


            return status;
        }

        public void Publish() {
            parameters.Tags = new System.Collections.Generic.HashSet<string>() { Message.Value };
            channel.Publish(parameters);
        }
    }
}

