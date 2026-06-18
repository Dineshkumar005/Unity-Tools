using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Dk_Utils.Events;

namespace Dk_Utils.Inputs
{

    public enum InputInitializeMode {
        Action,
        EventChannel,
        Local
    }


    [Serializable]
    public abstract class InputReceiver
    {
        public InputInitializeMode initializeMode;

        public InputAction action;
        public string actionName;
        public string actionMapName;

        public EventChannelReference channelReference;
        public BufferedInput bufferedInput = null;

        public abstract void StartListening();
        public abstract void StopListening();

        public abstract Type GetInputType();
        public abstract void Use();
    }

    [Serializable]
    public class InputReceiverBase<T> : InputReceiver
    {
        public T value {
            get {
                if (bufferedInput?.Value is T typedValue) {
                    return typedValue;
                }
                return default(T);
            }
            set {
                bufferedInput?.SetValue(value);
            }
        }

        public Action<T> onValueChanged;


        public override Type GetInputType() {
            return typeof(T);
        }

        protected bool isListening = false;

        public override void StartListening() {
            if (isListening && bufferedInput != null) {
                bufferedInput.onStarted -= OnStarted;
                bufferedInput.onPerformed -= OnPerformed;
                bufferedInput.onCanceled -= OnCanceled;
                bufferedInput.onValueChanged -= OnValueChanged;
            }

            switch (initializeMode) {
                case InputInitializeMode.Action:
                    action.Enable();
                    bufferedInput.Initialize(action);
                    break;
                case InputInitializeMode.EventChannel:
                    channelReference.Initialize();

                    EventServiceCallbackContext callbackContext = channelReference.RequestServiceProvider(new EventServiceRequestParameters {
                        Sender = this,
                        ServiceType = typeof(BufferedInput),
                        PublisherFilter = (publisher) => {
                            return publisher is InputSourceManager;
                        },
                        Parameter = this
                    });

                    callbackContext.TryGetValue(0, out bufferedInput);
                    break;
                case InputInitializeMode.Local:
                    break;
            }

            if(bufferedInput != null) {
                bufferedInput.onStarted += OnStarted;
                bufferedInput.onPerformed += OnPerformed;
                bufferedInput.onCanceled += OnCanceled;
                bufferedInput.onValueChanged += OnValueChanged;

                isListening = true;
            }
            else {
                isListening = false;
            }
        }

        public override void StopListening() {
            if (isListening && bufferedInput != null) {
                bufferedInput.onStarted -= OnStarted;
                bufferedInput.onPerformed -= OnPerformed;
                bufferedInput.onCanceled -= OnCanceled;
                bufferedInput.onValueChanged -= OnValueChanged;
            }

            isListening = false;
        }

        private void OnValueChanged(object value) {
            onValueChanged?.Invoke((T) Convert.ChangeType(value, typeof(T)));
        }

        public override void Use() {
            if (bufferedInput == null) {
                Debug.LogWarning("BufferedInput is not initialized. Call StartListening first.");
                return;
            }
            bufferedInput.Use();
        }

        public event Action<T, InputAction.CallbackContext> started;
        public event Action<T, InputAction.CallbackContext> performed;
        public event Action<T, InputAction.CallbackContext> canceled;

        internal void OnStarted(BufferedInput input, InputAction.CallbackContext context) {
            started?.Invoke(value, context);
        }
        internal void OnPerformed(BufferedInput input, InputAction.CallbackContext context) {
            performed?.Invoke(value, context);
        }
        internal void OnCanceled(BufferedInput input, InputAction.CallbackContext context) {
            canceled?.Invoke(value, context);
        }
    }
}