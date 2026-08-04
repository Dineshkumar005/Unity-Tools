using System;
using System.Reflection;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {

    public partial class ComponentAction {

        public interface IParameter {
            string ParameterTypeName { get; }
            string ParameterName { get; }
            object Value { get; }
            bool IsOptional { get; }
            public Type ParameterType { get; }

            public void Reset();

            public static IParameter GetParameter(ParameterInfo parameterInfo) {
                var genericType = parameterInfo.ParameterType;
                var parameterType = typeof(Parameter<>).MakeGenericType(genericType);
                var parameter = Activator.CreateInstance(parameterType, parameterInfo) as IParameter;
                return parameter;
            }
        }

        [Serializable]
        public class Parameter<T> : IParameter {
            [SerializeReference]
            private T value = default(T);

            private bool isValueType;

            [SerializeField, HideInInspector] public string parameterTypeName;
            [SerializeField, HideInInspector] public string parameterName;
            [SerializeField, HideInInspector] public bool isOptional = false;

            [SerializeField, HideInInspector] private T defaultValue = default(T);

            public string ParameterTypeName => parameterTypeName;
            public string ParameterName => parameterName;
            public object Value => value;
            public bool IsOptional => isOptional;
            public Type ParameterType => Type.GetType(parameterTypeName);

            public Parameter(ParameterInfo parameterInfo) {
                parameterName = parameterInfo.Name;
                parameterTypeName = parameterInfo.ParameterType.AssemblyQualifiedName;
                isOptional = parameterInfo.IsOptional;



                if (parameterInfo.HasDefaultValue) {
                    value = (T)parameterInfo.DefaultValue;
                    defaultValue = (T)parameterInfo.DefaultValue;
                }
            }

            public void Reset() {
                if (defaultValue == null) {
                    defaultValue = default(T);
                }
                value = defaultValue;
            }
        }
    }
}
