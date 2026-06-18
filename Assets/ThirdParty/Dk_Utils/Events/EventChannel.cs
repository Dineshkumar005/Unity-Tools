using System;
using System.Collections.Generic;
using UnityEngine;
//using Dk_Utils.Inventory;
//using System;
//using System.Collections.Generic;
//using UnityEngine.AddressableAssets;
//using UnityEngine.ResourceManagement.ResourceLocations;
//using System.Linq;
//using System.Threading.Tasks;


namespace Dk_Utils.Events
{
    [CreateAssetMenu(menuName = "Event Channel")]
    public class EventChannel : ScriptableObject {
        /*
        // EventFlooding support is not implemented in this version.
        // Possible future EventFlooding support ideas:
        // - FloodingMode: None, Global, PerEvent, PerListener
        // - FloodingStrategy: TimeWindow, FrameWindow, CountLimit
        // - FloodingConfig: duration, maxEvents, resetOnPublish
        // - Option to throttle or debounce event publishing
        // - Support for async event flooding with cancellation tokens
        // - Per-listener or per-event flooding override settings
        // - Integration with Unity's coroutine system for frame-based flooding
        // types : UseGlobalFlooding, Override

        // types : NoFlooding, Flooding,
        // Flooding types: TimeDuration, endOfFrame, 
        */

        [NonSerialized] public EventListener listeners = new EventListener();
        [NonSerialized] public EventService service = new EventService();

        internal string registryName = string.Empty;

        /*

        #region runtime build

        //[SerializeField] private bool visibleInRegistry = true;
        //[SerializeField] private bool isCurrent = false;


        //public static HashSet<string> registry = new HashSet<string>();
        //private static Dictionary<string, EventChannel> loadedRegistries = new Dictionary<string, EventChannel>();

        //private static Dictionary<string, string> resourcesEntries = new Dictionary<string, string>();
        //private static Dictionary<string, string> addressableEntries = new Dictionary<string, string>();

        //public static bool useAddressables = false;
        //public static Task runtimeRebuildRegistry = null;
        //public static bool isRegistryRebuilding = runtimeRebuildRegistry != null && !runtimeRebuildRegistry.IsCompleted;
        //public static bool isRegistryReady { get; private set; } = false;


        //public static EventChannel main { get; private set; }

        //[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        //private static void StatRuntimeInitialize() {
        //    isRegistryReady = false;
        //    runtimeRebuildRegistry = RuntimeRebuildRegistry();
        //    runtimeRebuildRegistry.ContinueWith(task => {
        //        isRegistryReady = true;
        //        if (task.IsFaulted) {
        //            Debug.LogError($"Failed to rebuild EventChannel registry: {task.Exception?.Message}");
        //        } else {
        //            Debug.Log("EventChannel registry rebuilt successfully.");
        //        }
        //    });
        //}

        //private static async Task RuntimeRebuildRegistry() {
        //    registry.Clear();
        //    loadedRegistries.Clear();

        //    main = null;

        //    if (useAddressables) {
        //        await LoadAddressableChannels();
        //    }
        //    LoadResourcesChannels();
        //}

        //private static async Task LoadAddressableChannels() {
        //    try {
        //        List<string> labels = new List<string>() {
        //            "Event Channel",
        //            "Preload"
        //        };
        //        var locationsHandle = Addressables.LoadResourceLocationsAsync(labels, Addressables.MergeMode.Intersection, typeof(EventChannel));
        //        await locationsHandle.Task;
        //        IList<IResourceLocation> locations = locationsHandle.Result;

        //        foreach (var location in locations) {
        //            var handle = Addressables.LoadAssetAsync<EventChannel>(location.PrimaryKey);
        //            await handle.Task;
        //            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Failed) {
        //                Debug.LogError($"Failed to load EventChannel from Addressables: {location.PrimaryKey}");
        //                continue;
        //            }

        //            var eventChannel = handle.Result;

        //            if (!eventChannel.visibleInRegistry) {
        //                Addressables.Release(handle);
        //                continue;
        //            }

        //            if (registry.Contains(eventChannel.name)) {
        //                Addressables.Release(handle);
        //                continue;
        //            }

        //            addressableEntries[eventChannel.name] = location.PrimaryKey;
        //            registry.Add(eventChannel.name);

        //            loadedRegistries[eventChannel.name] = eventChannel;

        //            if (main != null && eventChannel.isCurrent) {
        //                main = eventChannel;
        //            }
        //        }
        //        Addressables.Release(locationsHandle);

        //    } catch (Exception e) {
        //        Debug.LogError($"Error loading EventChannels: {e.Message}");
        //        return;
        //    }
        //}

        //public static EventChannel LoadAddressableEventChannel(string eventChannelAddress) {
        //    try {
        //        List<string> labels = new List<string>() {
        //            "Event Channel",
        //            eventChannelAddress
        //        };
        //        var locationsHandle = Addressables.LoadResourceLocationsAsync(labels, Addressables.MergeMode.Intersection, typeof(EventChannel));
        //        locationsHandle.WaitForCompletion();
        //        IList<IResourceLocation> locations = locationsHandle.Result;

        //        foreach (var location in locations) {
        //            var handle = Addressables.LoadAssetAsync<EventChannel>(location.PrimaryKey);
        //            handle.WaitForCompletion();
        //            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Failed) {
        //                Debug.LogError($"Failed to load EventChannel from Addressables: {location.PrimaryKey}");
        //                continue;
        //            }

        //            var eventChannel = handle.Result;

        //            if (!eventChannel.visibleInRegistry) {
        //                Addressables.Release(handle);
        //                continue;
        //            }

        //            if (registry.Contains(eventChannel.name)) {
        //                Addressables.Release(handle);
        //                continue;
        //            }

        //            addressableEntries[eventChannel.name] = location.PrimaryKey;
        //            registry.Add(eventChannel.name);

        //            loadedRegistries[eventChannel.name] = eventChannel;

        //            Addressables.Release(locationsHandle);
        //            return eventChannel;
        //        }
        //        Addressables.Release(locationsHandle);

        //    }
        //    catch (Exception e) {
        //        Debug.LogError($"Error loading EventChannels: {e.Message}");
        //        return null;
        //    }

        //    return null;
        //}


        //private static void LoadResourcesChannels() {
        //    var channels = Resources.LoadAll<EventChannel>("Preload");
        //    foreach (var channel in channels) {

        //        if (channel.visibleInRegistry) {
        //            if (registry.Contains(channel.name)) {
        //                Debug.LogWarning($"Channel already exists with name {channel.name}");
        //            }
        //            registry.Add(channel.name);
        //            resourcesEntries[channel.name] = channel.name;
        //            loadedRegistries[channel.name] = channel;

        //            if (main == null && channel.isCurrent) {
        //                main = channel;
        //                continue;
        //            }
        //        }
        //    }
        //}

        //public bool AddToRegistry() {
        //    if (!registry.Contains(name)) {
        //        registry.Add(name);
        //        loadedRegistries[name] = this;
        //        visibleInRegistry = true;
        //        return true;
        //    }
        //    return false;
        //}

        //public void RemoveFromRegistry() {
        //    if (registry.Contains(name)) {
        //        registry.Remove(name);
        //        loadedRegistries.Remove(name);
        //        visibleInRegistry = true;

        //        if(addressableEntries.ContainsKey(name)) {
        //            addressableEntries.Remove(name);
        //            Addressables.Release(this);
        //        } else if(resourcesEntries.ContainsKey(name)) {
        //            resourcesEntries.Remove(name);
        //            Resources.UnloadAsset(this);
        //        }
        //    }
        //}


        //private void OnDestroy() {
        //    if (registry.Contains(name)) {
        //        registry.Remove(name);
        //    }
        //}

        //public static EventChannel GetEventChannel(string name) {
        //    if(loadedRegistries.TryGetValue(name, out var channel)) {
        //        return channel;
        //    }

        //    if (registry.Contains(name)) {
        //        if(addressableEntries.TryGetValue(name, out var address)) {
        //            var handle = Addressables.LoadAssetAsync<EventChannel>(address);
        //            handle.WaitForCompletion();
        //            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded) {
        //                channel = handle.Result;
        //                loadedRegistries[name] = channel;
        //                return channel;
        //            } else {
        //                Debug.LogError($"Failed to load EventChannel from Addressables: {address}");
        //            }
        //        } else {
        //            channel = Resources.Load<EventChannel>(name);
        //            if (channel != null) {
        //                loadedRegistries[name] = channel;
        //                return channel;
        //            }
        //        }
        //    }
        //    return null;
        //}

        //public static EventChannel GetOrCreateEventChannel(string name, bool visibleInRegistry = true) {
        //    var channel = GetEventChannel(name);
        //    if (channel != null) {
        //        return channel;
        //    }

        //    channel = ScriptableObject.CreateInstance<EventChannel>();
        //    channel.name = name;
        //    channel.visibleInRegistry = visibleInRegistry;
        //    channel.AddToRegistry();

        //    return channel;
        //}

        #endregion runtime build
        */

        public void AddListener(EventListenerParameters parameters) {
            listeners.SubscribeListener(parameters);
        }

        public void RemoveListener(EventListenerParameters parameters) {
            listeners.UnsubscribeListener(parameters);
        }

        public void Publish(EventPublishParameters parameters) {
            listeners.Publish(parameters);
        }

        public void RegisterServiceProvider(EventServiceProviderParameters parameters) {
            service.RegisterServiceProvider(parameters);
        }

        public void UnregisterServiceProvider(EventServiceProviderParameters parameters) {
            service.UnregisterServiceProvider(parameters);
        }

        public EventServiceCallbackContext RequestServiceProvider(EventServiceRequestParameters parameters) {
            return service.RequestServiceProvider(parameters);
        }


        public void Clear() {
            listeners.Clear();
            service.Clear();
        }

        private void OnDestroy() {
            EventRegistry.Remove(this);
        }
    }
}
