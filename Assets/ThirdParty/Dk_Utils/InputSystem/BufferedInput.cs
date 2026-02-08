using Dk_Utils.Tools;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dk_Utils.Inputs
{

    [Serializable]
    public class BufferedInput
    {
        public enum InterruptGroup
        {
            Default,
            Group1,
            Group2,
            Group3,
            Group4,
            Group5
        }

        [HideInInspector]
        public string name;

        public bool started = true;
        public bool performed = true;
        public bool canceled = true;

        internal Action<BufferedInput, InputAction.CallbackContext> onStarted;
        internal Action<BufferedInput, InputAction.CallbackContext> onPerformed;
        internal Action<BufferedInput, InputAction.CallbackContext> onCanceled;


        public Action<BufferedInput> onRebindStart;
        public Action<BufferedInput> onRebindEnd;

        private object _value;
        private float timeStamp;
        private float bufferStartTimeStamp;

        private bool isInterrupted = false;
        public Action<object> onValueChanged;


        public object Value {
            get{
                if (!isBuffered || !IsBufferExpired) {
                    return _value;
                }
                return defaultValue;
            }
        }

        public float elapsedDuration => Time.time - timeStamp;
        public float elapsedBufferDuration => Time.time - bufferStartTimeStamp;

        public bool isBuffered = false;
        public float bufferDuration = 0.5f;
        private object defaultValue;

        public bool isActive { get; private set; } = false;

        public bool isInterruptible = false;
        public InterruptGroup interruptibleGroup;
        internal InputAction action;

        public bool IsBufferExpired => !isBuffered || timeStamp <= 0 || Time.time - timeStamp >= bufferDuration;

        public void SetValue(object value) {
            if(_value != value) {
                _value = value;
                onValueChanged?.Invoke(value);
                return;
            }
            _value = value;
        }

        private bool isConsumed = false;

        private InputAction.CallbackContext lastPerformedContext;
        private InputAction.CallbackContext lastCanceledContext;

        private Timing.CoroutineHandle bufferRoutine;

        public void Initialize(InputAction action) {
            defaultValue = null;
            timeStamp = 0;

            if (this.action != null) {
                this.action.started -= SetDefaultValue;
                this.action.started -= SetValue;
                this.action.performed -= SetValue;
                this.action.canceled -= SetValue;
            }

            this.action = action;
            action.started += SetDefaultValue;
            action.started += SetValue;
            action.performed += SetValue;
            action.canceled += SetValue;
        }

        public void Interrupt() {
            if (isInterruptible) {
                isInterrupted = true;
                Reset();
            }
        }

        private void SetDefaultValue(InputAction.CallbackContext ctx) {
            if (ctx.action.type == InputActionType.Button) {
                defaultValue = false;
            }
            else {
                defaultValue = Activator.CreateInstance(ctx.valueType);
            }

            action.started -= SetDefaultValue;
        }

        public void SetValue(InputAction.CallbackContext ctx) {

            if (started && ctx.started) {
                SetValue(ReadValue(ctx));

                timeStamp = Time.time;
                bufferStartTimeStamp = timeStamp;
                isInterrupted = false;

                InvokeAction(onStarted, ctx);
            }
            else if(!isInterruptible || !isInterrupted) {
                if (performed && ctx.performed) {
                    lastPerformedContext = ctx;
                    bufferStartTimeStamp = Time.time;

                    SetValue(ReadValue(ctx));
                    InvokeAction(onPerformed, ctx);
                }
                else if (canceled && ctx.canceled) {
                    lastCanceledContext = ctx;
                    if(!IsBufferExpired) {
                        return;
                    }

                    SetValue(defaultValue);
                    InvokeAction(onCanceled, ctx);
                }
            }

            StartBuffer();
        }

        public void InvokeAction(Action<BufferedInput, InputAction.CallbackContext> evt, InputAction.CallbackContext ctx) {
            isConsumed = false;

            if(evt != null) {
                foreach(Action<BufferedInput, InputAction.CallbackContext> handler in evt.GetInvocationList()) {
                    handler(this, ctx);

                    if(isConsumed) {
                        break;
                    }
                }
            }
        }

        public object ReadValue(InputAction.CallbackContext ctx) {
            return ctx.action.type switch {
                InputActionType.Button => ctx.ReadValueAsButton(),
                _ => ctx.ReadValueAsObject()
            };
        }

        public void Reset() {
            _value = defaultValue;
            timeStamp = 0;
        }

        public void Use() {
            isConsumed = true;
        }

        private void StartBuffer() {
            if (!isBuffered) {
                return;
            }

            if(bufferRoutine == null || !bufferRoutine.isRunning) {
                bufferRoutine = Timing.Start(BufferRoutine());
            }
        }

        private IEnumerator<Timing.TimingYieldInstruction> BufferRoutine() {
            if (!isBuffered) {
                yield break;
            }

            while (!IsBufferExpired) {
                if(elapsedBufferDuration == 0) {
                    yield return null;
                }

                if (performed) {
                    SetValue(Value);
                    InvokeAction(onPerformed, lastPerformedContext);
                }
                yield return null;
            }

            if (canceled) {
                SetValue(defaultValue);
                InvokeAction(onCanceled, lastCanceledContext);
            }

            bufferRoutine = null;
        }

        public void ResetBuffer() {
            bufferRoutine.Stop();
            bufferRoutine = null;
            timeStamp = 0;
            bufferStartTimeStamp = 0;
        }
    }
}