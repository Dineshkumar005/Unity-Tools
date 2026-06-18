using Dk_Utils.Attributes;
using Dk_Utils.Events;
using Dk_Utils.Inputs;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;


namespace Dk_Utils.UGUI
{

    public class UIInputController : MonoBehaviour
    {
        public enum InputSystemType
        {
            UnityInputSystem,
            EventSystem
        }

        public InputSystemType inputSystemType = InputSystemType.UnityInputSystem;

        [ShowIf(nameof(inputSystemType), InputSystemType.UnityInputSystem)]
        public InputSystemUIInputModule inputSystemUIInputModule;

        [ShowIf(nameof(inputSystemType), InputSystemType.UnityInputSystem)]
        public EventSystem eventSystem;

        [ShowIf(nameof(inputSystemType), InputSystemType.EventSystem)]
        public string eventChannelName;

        public EventChannel eventChannel;

        [ShowIf(nameof(inputSystemType), InputSystemType.EventSystem)]
        public string sourceName = "UIInputControllerSource";

        [ShowIf(nameof(inputSystemType), InputSystemType.EventSystem)]
        public string ActionMapName = "UIInputControllerActionMap";

        protected EventServiceRequestParameters serviceRequestParameters;

        private void Start() {
            if (inputSystemType == InputSystemType.EventSystem) {
                eventChannel = EventRegistry.GetEventChannel(eventChannelName);
                if (eventSystem == null) {
                    Debug.Log($"Event Channel '{eventChannelName}' not found");
                    return;
                }

                serviceRequestParameters = new EventServiceRequestParameters {
                    Sender = this,
                    ServiceType = typeof(InputActionMapContainer),
                    Parameter = ActionMapName,
                    PublisherFilter = (publisher) => {
                        return publisher is InputSourceManager inputSourceManager && inputSourceManager.name == sourceName;
                    },

                };

                var context = eventChannel.RequestServiceProvider(serviceRequestParameters);
                if (context.IsEmpty()) {
                    Debug.LogWarning($"No InputActionMapContainer found for ActionMapName: {ActionMapName} in source: {sourceName}");
                }
                else {
                    InputActionMapContainer actionMapContainer = context.eventData[0].EventData as InputActionMapContainer;
                    foreach (var action in actionMapContainer.actions) {
                        Debug.Log($"Action found: {action.name} in ActionMap: {actionMapContainer.name}");
                        //action.onStarted += (bi, ctx) => {
                        //    Debug.Log($"Action started: {action.name}:{bi.Value}");
                        //};

                        throw new NotImplementedException();
                    }
                }
            }
        }
    }
}