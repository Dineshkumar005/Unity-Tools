using Dk_Utils.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.Behavior.Events {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Publish Event", story: "Publish event with [Tags] on [Channel]", category: "Events", id: "c9db7ae8c9c916daae2c9058c144ba08")]
    public partial class PublishEventAction : EventAction {
        [SerializeReference] public BlackboardVariable<List<string>> Tags;

        private EventPublishParameters parameters;
        public PublishEventAction() {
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
            parameters.Tags = Tags.Value.ToHashSet();
            channel.Publish(parameters);
        }
    }
}

