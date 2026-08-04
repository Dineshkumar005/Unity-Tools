using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [Serializable]
    public partial class BlackBoardVariable<T> : IVariable {
        public string name;

        [SerializeField] internal T value;

        public T Value {
            get => value;
            set {
                if(!this.value.Equals(value)) {
                    this.value = value;
                    onValueChanged?.Invoke(this);
                }
            }
        }

        public Action<object> onValueChanged { get; set; }

        [SerializeField]
        internal VariableAccess access = VariableAccess.Exposed;

        public VariableAccess Visibility => access;
        public int ID { get; private set; }
        public string Name => name;

        [SerializeField, HideInInspector]
        private readonly bool isValueType;

        private bool isInitialized = false;

        // --- Constructors ---
        public BlackBoardVariable(string name, T initialValue, VariableAccess access = VariableAccess.Exposed) {
            this.name = name;
            value = initialValue;
            ID = this.name.GetHashCode();
            this.access = access;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable(string name, VariableAccess access = VariableAccess.Exposed) {
            this.name = name;
            value = default!;
            ID = this.name.GetHashCode();
            this.access = access;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable(T initialValue) {
            value = initialValue;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable() => isValueType = typeof(T).IsValueType;

        // --- Get / Set ---

        // Generic, type-safe getter without GC
        public T1 GetValue<T1>() {
            if (value is T1 typedValue) return typedValue;
            if (value == null && !typeof(T1).IsValueType) return default!;

#if UNITY_EDITOR
            Debug.LogWarning($"Property '{name}' type mismatch. Returning default {typeof(T1).Name}.");
#endif
            return default!;
        }

        // Zero-GC SetValue with T
        public void SetValue(T newValue) {
            value = newValue;
            onValueChanged?.Invoke(this);
        }

        public void SetValue(object newValue) {
            if (newValue is T typedValue) {
                value = typedValue;
                onValueChanged?.Invoke(this);
            }
            else if (newValue == null && !isValueType) {
                value = default!;           // direct write
                onValueChanged?.Invoke(this);
            }
#if UNITY_EDITOR
            else {
                Debug.LogWarning($"Cannot set property '{name}' to value of type {newValue?.GetType().Name ?? "null"}. Expected {typeof(T).Name}.");
            }
#endif
        }


        public void SetValueWithoutNotify(T newValue) => value = newValue;

        public void SetValueWithoutNotify(object newValue) {
            if (newValue is T typedValue)
                value = typedValue;
            else if (newValue == null && !isValueType)
                value = default!;
        }

        public int GetId() => ID;
        public object GetObjectValue() => value;
        public Type VariableType => typeof(T);

        public void Initialize() {
            if (!isInitialized) {
                ID = name.GetHashCode();
                isInitialized = true;
            }
        }

        public static implicit operator T(BlackBoardVariable<T> reference) {
            if (reference == null) return default!;
            return reference.value;
        }

        public object Clone() => new BlackBoardVariable<T>(name, value, access);
    }
}