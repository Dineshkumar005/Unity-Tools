using Dk_Utils.EditorTool;
using UnityEngine;

namespace Dk_Utils.Events
{
    [System.Serializable]
    public class EventChannelReference
    {
        public enum InitializeMode {
            Reference,
            Registry,
            Local,
            Create,
        }

        [SerializeField] private InitializeMode initializeMode;

        [SerializeField] private EventChannel channel;
        [SerializeField] private bool visibleInRegistry = false;
        [SerializeField] private bool availableLocal = false;

        [SerializeField] private string channelName;

        public bool isValid => channel != null;

        public EventChannelReference() {
        }
        public EventChannelReference(string name, InitializeMode mode, bool availableLocal = true, bool visibleInRegistry = false) {
            this.channelName = name;
            initializeMode = mode;
            this.availableLocal = availableLocal;
            this.visibleInRegistry = visibleInRegistry;
        }

        public EventChannelReference(EventChannel eventChannel) {
            channel = eventChannel;
            initializeMode = InitializeMode.Reference;
        }

        public void Initialize(string newChannelName = null) {
            Initialize(null, newChannelName);
        }

        public void Initialize(GameObject target, string newChannelName = null) {
            channelName = newChannelName ?? channelName;
            LocalEventChannels eventChannels = target?.GetComponent<LocalEventChannels>();

            switch (initializeMode) {
                case InitializeMode.Reference:
                    if(channel == null) {
                        Debug.LogWarning("Channel Reference is null");
                        return;
                    }
                    break;
                case InitializeMode.Registry:
                    channel = EventRegistry.GetOrCreateEventChannel(channelName);
                    break;
                case InitializeMode.Create:
                    channel = ScriptableObject.CreateInstance<EventChannel>();
                    channel.name = channelName;
                    if (visibleInRegistry) {
                        EventRegistry.Add(channel);
                    }
                    if (availableLocal) {
                        eventChannels.AddChannel(channel);
                    }
                    break;
                case InitializeMode.Local:
                    channel = eventChannels.GetOrCreateChannel(channelName);
                    break;
            }
        }

        public EventChannel GetChannel() { return channel; }

        public void AddListener(EventListenerParameters parameters) {
            if (!isValid) {
                return;
            }

            channel.AddListener(parameters);
        }

        public void RemoveListener(EventListenerParameters parameters) {
            if (!isValid) {
                return;
            }

            channel.RemoveListener(parameters);
        }

        public void Publish(EventPublishParameters parameters) {
            if (!isValid) {
                return;
            }

            channel.Publish(parameters);
        }

        public void RegisterServiceProvider(EventServiceProviderParameters parameters) {
            if (!isValid) {
                return;
            }

            channel.RegisterServiceProvider(parameters);
        }

        public void UnregisterServiceProvider(EventServiceProviderParameters parameters) {
            if (!isValid) {
                return;
            }

            channel.UnregisterServiceProvider(parameters);
        }

        public EventServiceCallbackContext RequestServiceProvider(EventServiceRequestParameters parameters) {
            if (!isValid) {
                return null;
            }

            return channel.RequestServiceProvider(parameters);
        }
    }
}