using System;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public interface IBlackBoardVariableReference {
        public string RequestedName { get; set; }
        Type ReferencedType { get; }
        bool AutoResolve { get; }

        IVariable variable { get; }

        void ResolveVariable(BlackBoard blackBoard);
    }


    [System.Serializable]
    public class BlackBoardVariableReference<T> : IBlackBoardVariableReference {

        [field: SerializeField]
        public string RequestedName { get; set; }


        [HideInInspector]
        public IVariable variable { get; protected set; }
        public bool AutoResolve { get; set; } = true;

        public Type ReferencedType => typeof(T);

        public T Value {
            get => variable.GetValue<T>();
            set {
                if(readOnly) {
                    Debug.Log("Unable to Write to Property. No Access");
                }
                else {
                    variable.SetValue(value);
                }
            }
        }

        public Action<object> onValueChanged {
            get => variable?.onValueChanged;
            set {
                if(variable != null) {
                    variable.onValueChanged = value;
                }
            }
        }

        internal T defaultValue = default(T);
        internal bool hasDefaultValue = false;

        private bool readOnly = false;

        public void SetVariable(IVariable property, bool readOnly = false) {


            this.variable = property;
            this.readOnly = readOnly;
        }

        public void ResolveVariable(BlackBoard blackBoard) {
            blackBoard.ResolveVariableReference(this, true);
        }

        public BlackBoardVariableReference(string name, bool autoResolve = true) {
            this.RequestedName = name;
            AutoResolve = autoResolve;
        }

        public BlackBoardVariableReference(string name, T defaultValue, bool autoResolve = true) {
            this.RequestedName = name;
            this.defaultValue = defaultValue;
            hasDefaultValue = true;
            AutoResolve = autoResolve;
        }

        public static implicit operator T(BlackBoardVariableReference<T> reference) {
            return reference.Value;
        }
    }
}
