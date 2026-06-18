using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Dk_Utils.StateMachine
{
    [MovedFrom("Dk_Utils")]
    public interface IVariable : ICloneable
    {
        string Name { get; }
        VariableAccess Visibility { get; }
        Type VariableType {  get; }

        int GetId();
        object GetObjectValue();

        Action<object> onValueChanged { get; set; }

        T GetValue<T>();
        void SetValue(object newValue);
        void SetValueWithoutNotify(object newValue);

        void Initialize();
    }
}