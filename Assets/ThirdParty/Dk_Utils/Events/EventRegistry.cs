using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Events
{
    public class EventRegistry : ScriptableObject
    {
        private static EventRegistry _instance;
        private static EventRegistry instance => _instance ??= CreateInstance<EventRegistry>();


        private static EventChannel _globalChannel;
        public static EventChannel global { 
            get {
                if( _globalChannel == null) {
                    _globalChannel = EventRegistry.GetOrCreateEventChannel("Global");
                }
                return _globalChannel;
            } 
        }


        private Dictionary<string, EventChannel> registry = new();

        public static EventChannel GetEventChannel(string name) {
            if (instance.registry.TryGetValue(name, out var channel)) {
                return channel;
            }
            return null;
        }

        public static EventChannel GetOrCreateEventChannel(string name) {
            if (instance.registry.TryGetValue(name, out var channel)) {
                return channel;
            }
            channel = CreateInstance<EventChannel>();
            channel.name = name;
            channel.registryName = name;
            instance.registry[name] = channel;
            return channel;
        }

        public static bool Add(EventChannel channel) {
            if (instance.registry.TryGetValue(channel.registryName, out var ch)){
                if(ch == channel) {
                    return true;
                }
                return false;
            }
            channel.registryName = channel.name;
            instance.registry[channel.name] = channel;
            return true;
        }

        public static void Remove(string name) {
            instance.registry.Remove(name);
        }

        public static void Remove(EventChannel channel) {
            if(channel != null)
                instance?.registry?.Remove(channel.registryName);
        }
    }
}