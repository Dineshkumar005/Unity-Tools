using Dk_Utils.Events;
using Dk_Utils.Stats;
using System;
using UnityEngine;


namespace Dk_Utils.StateMachine
{

    [System.Serializable]
    public class BlackBoardVariable<T> : IVariable
    {

        public string name;
        [SerializeField] internal T value;

        public T Value {
            get => value;
            set {
                this.value = value;
                onValueChanged?.Invoke(this);
            }
        }

        public Action<object> onValueChanged { get; set; }

        [SerializeField]
        internal VariableAccess access = VariableAccess.Exposed;

        public VariableAccess Visibility => access;

        public int ID { get; private set; }
        public string Name => name;

        public BlackBoardVariable(string name, T initialValue , VariableAccess access = VariableAccess.Exposed) {
            this.name = name;
            Value = initialValue;
            ID = this.name.GetHashCode();
            this.access = access;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable(string name, VariableAccess access = VariableAccess.Exposed) {
            this.name = name;
            Value = default(T);
            ID = this.name.GetHashCode();
            this.access = access;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable(T initialValue) {
            Value = initialValue;
            isValueType = typeof(T).IsValueType;
        }

        public BlackBoardVariable() {
        }

        public int GetId() => ID;
        public object GetObjectValue() => Value;
        public Type VariableType => typeof(T);

        private bool isInitialized = false;

        [SerializeField, HideInInspector]
        private readonly bool isValueType;


        public T1 GetValue<T1>() {
            if (Value is T1 typedValue) {
                return typedValue;
            }
            else {
                Debug.LogWarning($"Property '{name}' is not of type {typeof(T1).Name}. Returning default value.");
                return default;
            }
        }
        public void Initialize() {
            if (!isInitialized) {
                ID = name.GetHashCode();
                isInitialized = true;
            }
        }

        public void SetValue(object newValue) {
            if (newValue is T typedValue) {
                Value = typedValue;
            } else if(newValue == null && !isValueType) {
                Value = default;
            } else {
                Debug.LogWarning($"Cannot set property '{name}' to value of type {newValue.GetType().Name}. Expected type: {typeof(T).Name}.");
            }
        }

        public static implicit operator T(BlackBoardVariable<T> reference) {
            return reference.Value;
        }

        public object Clone() {
            return new BlackBoardVariable<T>(name, value, access);
        }
    }
}