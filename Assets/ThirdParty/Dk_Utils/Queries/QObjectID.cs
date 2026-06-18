using Dk_Utils.Events;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Queries
{
    public class QObjectID : ObjectID
    {
        public const string ADD_TAG = "Add";
        public const string REMOVE_TAG = "Remove";
        public const string UPDATE_TAG = "Update";


        [SerializeField] private List<string> channels = new();


        private List<EventChannel> eventChannels = new();
        private EventPublishParameters publishParameters;
        private bool isInitialized = false;

        private void Awake() {
            InitializeChannelsAndParameters();
            OnObjectIDChanged += UpdateObjectID;
            PublishObjectID(ADD_TAG);
        }

        private void OnEnable() {
            if (isInitialized) {
                PublishObjectID(ADD_TAG);
            }
        }

        private void InitializeChannelsAndParameters() {

            foreach (var channel in channels) {
                eventChannels.Add(EventRegistry.GetOrCreateEventChannel(channel));
            }

            publishParameters = new EventPublishParameters() {
                EventName = "UpdateObjectID",
                EventType = typeof(GameObject),
                Tags = new(),
                Sender = this,
            };

            isInitialized = true;
        }

        private void UpdateObjectID(string ID) {
            PublishObjectID(UPDATE_TAG);
        }

        private void PublishObjectID(string Tag) {
            publishParameters.Tags.Clear();
            publishParameters.Tags.Add(Tag);
            publishParameters.EventData = UniqueID.GetHashCode();

            foreach (var channel in eventChannels) {
                channel.Publish(publishParameters);
            }
        }

        private void OnDisable() {
            OnObjectIDChanged -= UpdateObjectID;
            PublishObjectID(REMOVE_TAG);
        }
    }
}
