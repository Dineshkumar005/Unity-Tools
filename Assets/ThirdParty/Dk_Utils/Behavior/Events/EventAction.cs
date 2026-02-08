using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Dk_Utils.Events;
using EventChannel = Dk_Utils.Events.EventChannel;

namespace Dk_Utils.Behavior.Events {

    [System.Serializable]
    public abstract class EventAction : Action {
        
        public virtual EventChannel channel {  get; set; }

        [SerializeReference] public BlackboardVariable<string> Channel;

        public virtual void Initialize(GameObject target) {
            channel = target.GetComponent<LocalEventChannels>().GetOrCreateChannel(Channel.Value);
        }

        protected override Status OnStart() {
            Initialize(GameObject);

            if (channel == null) {
                LogFailure("No EventChannel assigned.");
                return Status.Failure;
            }

            return Status.Running;
        }
    }
}