using System;
using UnityEngine;


namespace Dk_Utils.StateMachine {
    public interface IBlackBoardVariableRef {
        public string RequestedName { get; set; }
        Type ReferencedType { get; }
        bool AutoResolve { get; }

        //internal IVariable variable { get; }

        void ResolveVariable(BlackBoard blackBoard);
    }

    [Serializable]
    public class BlackBoardVariableRef<T> : IBlackBoardVariableRef {
        [field: SerializeField]
        public string RequestedName { get; set; }

        [HideInInspector]
        internal IVariable variable { get; set; }

        public bool AutoResolve { get; set; } = true;
        public Type ReferencedType => typeof(T);

        internal T defaultValue = default!;
        internal bool hasDefaultValue = false;

        private bool readOnly = false;

        public T Value {
            get {
                if (variable == null)
                    return hasDefaultValue ? defaultValue : default!;

                if (variable is BlackBoardVariable<T> typedVar)
                    return typedVar.value; // zero-GC direct access

                return variable.GetValue<T>();
            }
            set {
                if (readOnly) {
#if UNITY_EDITOR
                    Debug.LogWarning($"Unable to write to property '{RequestedName}'. It is read-only.");
#endif
                    return;
                }

                if (variable is BlackBoardVariable<T> typedVar) {
                    if (!typedVar.value.Equals(value)) {
                        typedVar.value = value;
                        typedVar.onValueChanged?.Invoke(typedVar);
                    }
                }
                else {
                    variable?.SetValue(value);
                }
            }
        }

        public Action<object> onValueChanged {
            get => variable?.onValueChanged;
            set { if (variable != null) variable.onValueChanged = value; }
        }

        // --- Methods ---
        public void SetVariable(IVariable property, bool readOnly = false) {
            variable = property;
            this.readOnly = readOnly;
        }

        public void ResolveVariable(BlackBoard blackBoard) {
            blackBoard.ResolveVariableReference(this, true);
        }

        public void SetValueWithOutNotify(T value) {
            if (readOnly) return;

            if (variable is BlackBoardVariable<T> typedVar)
                typedVar.value = value;
            else
                variable?.SetValueWithoutNotify(value);
        }

        public BlackBoardVariableRef(string name, bool autoResolve = true) {
            RequestedName = name;
            AutoResolve = autoResolve;
        }

        public BlackBoardVariableRef(string name, T defaultValue, bool autoResolve = true) {
            RequestedName = name;
            this.defaultValue = defaultValue;
            hasDefaultValue = true;
            AutoResolve = autoResolve;
        }

        public static implicit operator T(BlackBoardVariableRef<T> reference) {
            if (reference == null) return default!;
            return reference.Value;
        }
    }
}
