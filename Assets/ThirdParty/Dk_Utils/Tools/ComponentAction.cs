using Dk_Utils.EditorTool;
using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Dk_Utils.UnityTools {
    [Serializable]
    public class ComponentAction {

        public enum ComponentSource {
            Self,
            Parent,
            Children,
            Custom
        }

        #region paramters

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
                if(defaultValue == null) {
                    defaultValue = default(T);
                }
                value = defaultValue;
            }


        }

        #endregion

        [SerializeField] private string methodDisplayName;
        [SerializeField, SelectType(typeof(Component))] private string componentName;
        [SerializeField] private ComponentSource componentSource = ComponentSource.Self;
        [SerializeField, ShowIf(nameof(componentSource), ComponentSource.Custom)] private GameObject source;

        private bool hasParameters => parametersList.Count > 0;
        [SerializeReference] internal List<IParameter> parametersList = new List<IParameter>();

        [SerializeField, HideInInspector] private string methodName;
        [SerializeField, HideInInspector] private string methodID;

        private MethodInfo targetMethod;
        private Type componentType;
        private object[] parametersValues = null;
        private bool isInitialized = false;

        public void RuntimeInit() {
            if (string.IsNullOrEmpty(componentName)) {
                Debug.LogError("Component name is empty.");
                return;
            }

            componentType = GetType(componentName);

            if (componentType == null) {
                Debug.LogError($"Type {componentName} not found.");
                return;
            }

            if (string.IsNullOrEmpty(methodName) || string.IsNullOrEmpty(methodID)) {
                Debug.LogError("Method name or Id is null.");
                return;
            }

            targetMethod = componentType.GetMethods().First(m => m.Name == methodName && m.GetMethodId() == methodID);
            if (targetMethod == null) {
                Debug.LogError(methodDisplayName + " Method not found");
                return;
            }

            if (!ValidateParameters(targetMethod)) {
                Debug.Log("Invalid Parameters");
                return;
            }

            parametersValues = parametersList.Select(x => x.Value).ToArray();
            isInitialized = true;
        }


        #region editor
        internal void UpdateMethodInfo(MethodInfo methodInfo) {
            if (methodInfo == null) {
                methodName = string.Empty;
                methodID = string.Empty;
                parametersList.Clear();
                return;
            }

            methodName = methodInfo.Name;
            methodID = methodInfo.GetMethodId();

            var parametersInfo = methodInfo.GetParameters();
            parametersList.Clear();

            for (int i = 0; i < parametersInfo.Length; i++) {
                parametersList.Add(IParameter.GetParameter(parametersInfo[i]));
            }
        }


        internal bool ValidateParameters(MethodInfo targetMethod) {
            var parameterInfoList = targetMethod.GetParameters();
            if (parameterInfoList.Length <= 0) {
                return true;
            }

            if (parameterInfoList.Length != parametersList.Count) {
                return false;
            }

            for (int i = 0; i < parameterInfoList.Length; i++) {
                var parameterInfo = parameterInfoList[i];
                var parameterValue = parametersList[i];

                if (parameterValue.ParameterType != parameterInfo.ParameterType) {
                    return false;
                }


                if (!parameterValue.Value.GetType().IsAssignableFrom(parameterInfo.ParameterType)) {
                    return false;
                }
            }

            return true;
        }

        #endregion

        public static Type GetType(string typeName) {
            //if (Application.isPlaying) {
            //    return Type.GetType(typeName);
            //}
            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.AssemblyQualifiedName == typeName);
        }

        public bool Initialize() {
            if (isInitialized) {
                return true;
            }

            RuntimeInit();
            return isInitialized;
        }

        public virtual void Execute(GameObject gameObject) {
            if (!isInitialized) {
                if (!Initialize()) {
                    Debug.LogError("Action is not initialized.");
                    return;
                }
            }

            Component component = GetTargetComponent(gameObject, componentType, componentSource);

            if (component == null) {
                Debug.LogError($"Component {componentName} not found.");
                return;
            }


            if (hasParameters) {
                targetMethod.Invoke(component, parametersValues);
            }
            else {
                targetMethod.Invoke(component, null);

            }
        }

        public virtual bool Execute(GameObject gameObject, params object[] parameters) {
            if (!isInitialized) {
                if (!Initialize()) {
                    Debug.LogError("Behaviour not initialized.");
                    return false;
                }
            }


            Component component = GetTargetComponent(gameObject, componentType, componentSource);

            if (component == null) {
                Debug.LogError($"Component {componentName} not found.");
                return false;
            }

            if (hasParameters) {
                // check if parameters are null, and add default values
                //methodCache.DynamicInvoke(parameters);
                if (!IsParametersValid(parameters)) {
                    Debug.LogError("Invalid Parameters");
                    return false;
                }

                targetMethod.Invoke(component, parameters);
            }
            else {
                targetMethod.Invoke(component, null);
            }

            return true;
        }

        public bool IsParametersValid(params object[] parameters) {
            if (parameters.Length > parametersList.Count) {
                return false;
            }

            for (int i = 0; i < parametersList.Count; i++) {
                var parameter = parametersList[i];

                if (parameters.Length < i || parameters[i] == null) {
                    if (parameter.IsOptional) {
                        continue;
                    }
                    return false;
                }

                if (!parameters[i].GetType().IsAssignableFrom(parameter.ParameterType)) {
                    return false;
                }
            }

            return true;
        }

        private Component GetTargetComponent(GameObject go, Type type, ComponentSource source) {
            switch (source) {
                case ComponentSource.Self:
                    return go.GetComponent(type);
                case ComponentSource.Parent:
                    return go.GetComponentInParent(type, true);
                case ComponentSource.Children:
                    return go.GetComponentInChildren(type);
                case ComponentSource.Custom:
                    return this.source.GetComponent(type);
                default:
                    return null;
            }
        }

    }
}
