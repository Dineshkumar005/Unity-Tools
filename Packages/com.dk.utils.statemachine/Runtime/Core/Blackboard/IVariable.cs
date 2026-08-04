using System;

namespace Dk_Utils.StateMachine {
    public interface IVariable : ICloneable {
        string Name { get; }
        VariableAccess Visibility { get; }
        Type VariableType { get; }

        int GetId();
        object GetObjectValue();

        Action<object> onValueChanged { get; set; }

        T GetValue<T>();
        void SetValue(object newValue);
        void SetValueWithoutNotify(object newValue);

        void Initialize();
    }
}