using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dk_Utils.InputSystem {
    [System.Serializable]
    public class InputActionMapContainer {
        public string name;

        public bool enabled { get; private set; } = false;

        [HideInInspector, NonSerialized]
        public Dictionary<BufferedInput.InterruptGroup, List<BufferedInput>> interruptGroups = new Dictionary<BufferedInput.InterruptGroup, List<BufferedInput>>();
        public BufferedInput[] actions;

        internal Dictionary<string, List<InputBinding>> overrideBindings = new();
        internal InputActionMap actionMap;

        internal void Initialize(InputActionMap actionMap, Dictionary<string, List<InputBinding>> overrides = null) {
            interruptGroups.Clear();
            overrideBindings = overrides;
            this.actionMap = actionMap;

            for (int i = 0; i < actions.Length; i++) {
                var action = actions[i];
                action.Initialize(actionMap.actions[i]);

                if (overrideBindings != null && overrideBindings.TryGetValue(action.name, out List<InputBinding> bindings)) {
                    foreach (InputBinding binding in bindings) {
                        action.action.ApplyBindingOverride(binding);
                    }
                }

                if (actions[i].isInterruptible) {
                    actions[i].onStarted += (input, context) => SetValue(input);
                    if (!interruptGroups.ContainsKey(action.interruptibleGroup)) {
                        interruptGroups[action.interruptibleGroup] = new List<BufferedInput>();
                    }
                    interruptGroups[action.interruptibleGroup].Add(action);
                }
            }
        }

        internal virtual void SetValue(BufferedInput input) {
            if (interruptGroups.TryGetValue(input.interruptibleGroup, out var group)) {
                foreach (var bufferedInput in group) {
                    if (bufferedInput != input) {
                        bufferedInput.Reset();
                    }
                }
            }
        }

        public void Enable() {
            foreach (var input in actions) {
                input.action.Enable();
            }
            enabled = true;
        }

        public void Disable() {
            foreach (var input in actions) {
                input.action.Enable();
            }
            enabled = false;
        }
    }
}
