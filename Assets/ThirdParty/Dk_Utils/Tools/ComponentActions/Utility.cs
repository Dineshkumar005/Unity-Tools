using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {

    public partial class ComponentAction {

        internal class Utility {

            private static readonly Dictionary<string, Func<Component, object[], object>> delegateCache = new();


            public static Executor Build(ComponentAction action) {
                if (action == null) {
                    return null;
                }

                if (string.IsNullOrEmpty(action.componentName)) {
                    Debug.LogError("Component name is empty.");
                    return null;
                }

                var componentType = GetType(action.componentName);

                if (componentType == null) {
                    Debug.LogError($"Type {action.componentName} not found.");
                    return null;
                }

                if (string.IsNullOrEmpty(action.methodName) || string.IsNullOrEmpty(action.methodID)) {
                    Debug.LogError("Method name or Id is null.");
                    return null;
                }

                MethodInfo targetMethod = null;
                var methods = componentType.GetMethods();
                for (int i = 0; i < methods.Length; i++) {
                    MethodInfo method = methods[i];
                    if (method.Name == action.methodName && method.GetMethodId() == action.methodID) {
                        targetMethod = method;
                        break;
                    }
                }

                if (targetMethod == null) {
                    Debug.LogError(action.methodDisplayName + " Method not found");
                    return null;
                }

                if (!ValidateDefaultParameters(action, targetMethod)) {
                    Debug.LogError("Invalid parameters for method: " + action.methodDisplayName);
                    return null;
                }

                object[] parametersValues = new object[action.parametersList.Count];
                for (int i = 0; i < parametersValues.Length; i++) {
                    parametersValues[i] = action.parametersList[i].Value;
                }

                return new Executor() {
                    componentType = componentType,
                    method = targetMethod,
                    parameters = parametersValues,
                    isStaticMethod = targetMethod.IsStatic,
                    methodCache = GetDelegate(componentType, action.methodName, action.methodID)
                };
            }

            public static Type GetType(string typeName) {
                if (string.IsNullOrWhiteSpace(typeName)) {
                    return null;
                }


                if (typeCache.TryGetValue(typeName, out var type)) {
                    return type;
                }

                type = Type.GetType(typeName);
                if (type != null) {
                    typeCache[typeName] = type;
                    return type;
                }

                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
                    type = asm.GetType(typeName);
                    if (type != null) {
                        typeCache[typeName] = type;
                        return type;
                    }
                }

                return null;
            }

            #region editor
            internal static void UpdateMethodInfo(ComponentAction action, MethodInfo methodInfo) {
                if (methodInfo == null) {
                    action.methodName = string.Empty;
                    action.methodID = string.Empty;
                    action.parametersList.Clear();
                    return;
                }

                action.methodName = methodInfo.Name;
                action.methodID = methodInfo.GetMethodId();

                var parametersInfo = methodInfo.GetParameters();
                action.parametersList.Clear();

                for (int i = 0; i < parametersInfo.Length; i++) {
                    action.parametersList.Add(IParameter.GetParameter(parametersInfo[i]));
                }
            }


            internal static bool ValidateDefaultParameters(ComponentAction action, MethodInfo targetMethod) {
                var parameterInfoList = targetMethod.GetParameters();
                if (parameterInfoList.Length <= 0) {
                    return true;
                }

                if (parameterInfoList.Length != action.parametersList.Count) {
                    return false;
                }

                for (int i = 0; i < parameterInfoList.Length; i++) {
                    var parameterInfo = parameterInfoList[i];
                    var parameterValue = action.parametersList[i];

                    if (parameterValue.ParameterType != parameterInfo.ParameterType) {
                        return false;
                    }


                    if (!parameterInfo.ParameterType.IsAssignableFrom(parameterValue.Value.GetType())) {
                        return false;
                    }
                }

                return true;
            }

            #endregion




            private static Func<Component, object[], object> GetDelegate(Type componentType, string methodName, string methodID) {

                if (delegateCache.TryGetValue(methodID, out var _delegate)) {
                    return _delegate;
                }

                MethodInfo targetMethod = null;
                var methods = componentType.GetMethods();
                for (int i = 0; i < methods.Length; i++) {
                    MethodInfo method = methods[i];
                    if (method.Name == methodName && method.GetMethodId() == methodID) {
                        targetMethod = method;
                        break;
                    }
                }


                _delegate = BuildDelegate(targetMethod);
                if(_delegate != null) {
                    delegateCache[methodID] = _delegate;
                }

                return _delegate;
            }

            private static Func<Component, object[], object> BuildDelegate(MethodInfo method) {
                var instanceParam = Expression.Parameter(typeof(Component), "instance");
                var argsParam = Expression.Parameter(typeof(object[]), "args");

                var paramInfos = method.GetParameters();
                var arguments = new Expression[paramInfos.Length];

                for (int i = 0; i < paramInfos.Length; i++) {

                    var index = Expression.Constant(i);
                    var paramType = paramInfos[i].ParameterType;

                    var argAccess = Expression.ArrayIndex(argsParam, index);

                    var castArg = Expression.Convert(argAccess, paramType);

                    arguments[i] = castArg;
                }

                Expression call;

                if (method.IsStatic) {
                    call = Expression.Call(method, arguments);
                }
                else {
                    var instanceCast = Expression.Convert(instanceParam, method.DeclaringType);
                    call = Expression.Call(instanceCast, method, arguments);
                }

                Expression body;

                if (method.ReturnType == typeof(void)) {
                    body = Expression.Block(call, Expression.Constant(null));
                }
                else {
                    body = Expression.Convert(call, typeof(object));
                }

                var lambda = Expression.Lambda<Func<Component, object[], object>>(
                    body,
                    instanceParam,
                    argsParam
                );

                return lambda.Compile();
            }
        }


        }
    }


