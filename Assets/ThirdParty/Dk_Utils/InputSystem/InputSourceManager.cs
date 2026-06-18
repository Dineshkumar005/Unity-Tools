using Dk_Utils.Events;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dk_Utils.Inputs
{
    [CreateAssetMenu(menuName = "Input Source Manager")]
    public class InputSourceManager : ScriptableObject
    {
        public enum InputEventRequestType
        {
            Disable,
            Enable,
            RebindStart,
            RebindEnd,
        }

        public class InputRequest
        {
            public InputEventRequestType requestType;
            public string message;
            public object data;
        }

        public InputActionAsset inputActions;
        public EventChannelReference channelReference;

        [Space(10)]
        public List<InputActionMapContainer> actionMapContainer = new List<InputActionMapContainer>();
        private List<InputActionMapContainer> activeMaps = new List<InputActionMapContainer>();

        private EventServiceProviderParameters bufferedInputServiceParameters;
        private EventServiceProviderParameters actionMapServiceProviderParameters;
        private EventListenerParameters inputEventsListenerParameters;

        private bool isRegistered = false;

        private void OnEnable() {
            Initialize(); 

#if UNITY_EDITOR
            Refresh();
#endif
        }

        public void Initialize() {

            channelReference.Initialize();

            bufferedInputServiceParameters = new EventServiceProviderParameters {
                Sender = this,
                ServiceType = typeof(BufferedInput),
                Callback = GetBufferedInput
            };

            actionMapServiceProviderParameters = new EventServiceProviderParameters {
                Sender = this,
                ServiceType = typeof(InputActionMapContainer),
                Callback = GetActionMapContainer
            };

            inputEventsListenerParameters = new EventListenerParameters() {

                EventType = typeof(InputRequest),
                DataFilter = obj => obj is InputRequest,
                Callback = OnInputEventCallback
            };

            foreach(var container in actionMapContainer) {
                var map = inputActions.actionMaps.First(x => x.name == container.name);
                container.Initialize(map);
            }
        }

        public object GetActionMapContainer(object data) {
            if (data is string actionMapName) {
                foreach (var actionMap in actionMapContainer) {
                    if (actionMap.name == actionMapName) {
                        return actionMap;
                    }
                }
            } 
            return null;
        }

        public object GetBufferedInput(object data) {
            if (data is InputReceiver inputReceiver) {
                foreach (var actionMap in actionMapContainer) {
                    if (actionMap.name != inputReceiver.actionMapName) {
                        continue;
                    }
                    foreach (var action in actionMap.actions) {
                        if (action.name == inputReceiver.actionName) {
                            return action;
                        }
                    }
                }
            }
            return null;
        }

        public void Enable(string mapName) {
            foreach (var map in actionMapContainer) {
                if (map.name == mapName) {
                    map.Enable();
                    break;
                }
            }
        }

        public void Disable(string mapName = null) {
            bool disableAll = string.IsNullOrWhiteSpace(mapName);

            foreach (var map in actionMapContainer) {
                if (disableAll) {
                    map.Disable();
                    continue;
                }

                if (map.name == mapName) {
                    map.Disable();
                    break;
                }
            }
        }

        private void OnInputEventCallback(EventListenerCallbackContext cc) {
            if (cc.EventData is InputRequest request) {
                switch (request.requestType) {
                    case InputEventRequestType.Disable:
                        Disable(request.message);
                        return;
                    case InputEventRequestType.Enable:
                        Enable(request.message);
                        return;
                    case InputEventRequestType.RebindStart:
                        foreach (var map in actionMapContainer) {
                            activeMaps.Clear();
                            if (map.enabled) {
                                activeMaps.Add(map);
                            }
                        }
                        return;
                    case InputEventRequestType.RebindEnd:
                        foreach (var map in actionMapContainer) {
                            if (activeMaps.Contains(map)) {
                                map.Enable();
                            }
                        }
                        return;
                }
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Refresh")]
        public void Refresh() {
            if(inputActions == null) {
                return;
            }

            List<InputActionMap> inputActionMaps = inputActions.actionMaps.ToList();
            List<InputActionMapContainer> old = actionMapContainer.ToList();

            foreach(var container in actionMapContainer) {

                InputActionMap actionMap = inputActions.actionMaps.First((x) => x.name == container.name);
                if(actionMap == null) {
                    continue;
                }

                inputActionMaps.Remove(actionMap);
                old.Remove(container);

                List<BufferedInput> bufferedInputs = container.actions.ToList();
                List<InputAction> actions = actionMap.actions.ToList();

                BufferedInput[] newBufferedInputs = new BufferedInput[actions.Count];
                int index = 0;


                for (int i = 0; i < actionMap.actions.Count; i++) {
                    BufferedInput bufferedInput = container.actions.FirstOrDefault((x) => x.name == actionMap.actions[i].name);
                    if(bufferedInput == null) {
                        bufferedInput = new BufferedInput {
                            name = actionMap.actions[i].name,
                            isBuffered = false,
                            bufferDuration = 0.5f,
                        };
                        
                        newBufferedInputs[index++] =bufferedInput;
                        actions.Remove(actionMap.actions[i]);
                    }
                    else {
                        newBufferedInputs[index++] = bufferedInput;
                        bufferedInputs.Remove(bufferedInput);
                        actions.Remove(actionMap.actions[i]);
                    }
                }

                container.actions = newBufferedInputs;
            }

            foreach(var container in old) {
                actionMapContainer.Remove(container);
            }

            foreach (var map in inputActionMaps) {
                var container = new InputActionMapContainer {
                    name = map.name,
                    actions = new BufferedInput[map.actions.Count()]
                };

                for (int i = 0; i < map.actions.Count(); i++) {
                    var action = map.actions[i];
                    var bufferedInput = new BufferedInput {
                        name = action.name,
                        isBuffered = false,
                        bufferDuration = 0.5f,
                    };
                    container.actions[i] = bufferedInput;
                }

                actionMapContainer.Add(container);
            }
        }

        public void Reset() {
            if (inputActions == null) return;

            actionMapContainer.Clear();

            foreach (var map in inputActions.actionMaps) {
                var container = new InputActionMapContainer {
                    name = map.name,
                    actions = new BufferedInput[map.actions.Count()]
                };

                for(int i = 0; i < map.actions.Count(); i++) {
                    var action = map.actions[i];
                    var bufferedInput = new BufferedInput {
                        name = action.name,
                        isBuffered = false,
                        bufferDuration = 0.5f
                    };
                    container.actions[i] = bufferedInput;
                }

                actionMapContainer.Add(container);
            }
        }
#endif

        public void RegisterService() {

            channelReference?.RegisterServiceProvider(bufferedInputServiceParameters);
            channelReference?.RegisterServiceProvider(actionMapServiceProviderParameters);
            channelReference?.AddListener(inputEventsListenerParameters);

            isRegistered = true;
        }

        public void UnregisterService() {
            if (!isRegistered) {
                return;
            }

            channelReference?.UnregisterServiceProvider(bufferedInputServiceParameters);
            channelReference?.UnregisterServiceProvider(actionMapServiceProviderParameters);
            channelReference?.RemoveListener(inputEventsListenerParameters);
        }

        private void OnDisable() {
            if (isRegistered) {
                return;
            }

            UnregisterService();
        }
    }
}


