using Dk_Utils.Events;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dk_Utils.Inputs {
    public class LocalInputManager : MonoBehaviour {

        [SerializeField] private List<LocalInput> inputs = new();

        [System.Serializable]   
        public class LocalInput {
            public string name;
            public InputAction action;
            public BufferedInput bufferedInput;

            public void Initialize() {
                bufferedInput.Initialize(action);
            }

            public void Enable() {
                action.Enable();
            }

            public void Disable() {
                action.Disable();
            }
        }


        private void Awake() {
            Initialize();
        }

        private void Start() {
            StartListening();
            EnableService();            
        }

        public virtual void Initialize() {
            foreach (var input in inputs) {
                input.Initialize();
            }
        }

        public void StartListening() {
            foreach (var input in inputs) {
                input.Enable();
            }
        }

        private void EnableService() {
            var channel = GetComponent<LocalEventChannels>()?.defaultChannel;
            EventServiceProviderParameters parameters = new EventServiceProviderParameters {
                ServiceType = typeof(InputReceiver),
                Callback = (val) => {
                    if(val is string name) {
                        for(int i = 0; i < inputs.Count; i++) {
                            if (inputs[i].name == name)
                                return inputs[i];
                        }
                    }
                    return null;
                }
            };

            channel?.RegisterServiceProvider(parameters);
        }

        public BufferedInput GetInput(string input) {
            for (int i = 0; i < inputs.Count; i++) {
                if(inputs[i].name == name)
                    return inputs[i].bufferedInput;
            }
            return null;
        }
    }
}