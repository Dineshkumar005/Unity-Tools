using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Events {
    public class LocalEventChannels : MonoBehaviour {
        [SerializeField] private string defaultChannelName;
        [SerializeField] private string[] channelNames;

        private EventChannel _defaultChannel;
        [HideInInspector]
        public EventChannel defaultChannel {
            get {
                if (_defaultChannel == null) {
                    _defaultChannel = AddChannel(defaultChannelName);
                }
                return _defaultChannel;
            }
        }

        private Dictionary<string, EventChannel> channelMap = new();

        private void Awake() {
            _defaultChannel = AddChannel(defaultChannelName);

            foreach (var chName in channelNames) {
                AddChannel(chName);
            }
        }

        public EventChannel AddChannel(string channelName) {
            if (channelMap.ContainsKey(channelName)) {
                return channelMap[channelName];
            }
            var channel = ScriptableObject.CreateInstance<EventChannel>();
            channel.name = channelName;

            channelMap.Add(channel.name, channel);
            return channel;
        }

        public EventChannel GetChannel(string channelName) {
            if (channelMap.ContainsKey(channelName)) {
                return channelMap[channelName];
            }

            return null;
        }

        public EventChannel GetOrCreateChannel(string channelName) {
            if (channelMap.ContainsKey(channelName)) {
                return channelMap[channelName];
            }

            var channel = ScriptableObject.CreateInstance<EventChannel>();
            channel.name = channelName;

            channelMap.Add(channel.name, channel);

            return channel;
        }

        public bool AddChannel(EventChannel channel) {
            if (channel != null || channelMap.ContainsKey(channel.name)) {
                return false;
            }

            channelMap[channel.name] = channel;
            return true;
        }
    }
}