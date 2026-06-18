using System;
using System.Reflection;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {

    public partial class ComponentAction {
        internal class Executor {
            internal Type componentType;
            internal object[] parameters;
            internal MethodInfo method;
            internal Func<Component, object[], object> methodCache;
            internal bool isStaticMethod;

            internal bool haveParameters => parameters.Length > 0;


            // check param and compoent before call !componentType.IsInstanceOfType(component)
            public virtual bool Execute(Component component) {
                var finalParams = parameters.Length == 0 ? this.parameters : parameters;
                methodCache(component, parameters);

                if (haveParameters) {

                    //method.Invoke(component, finalParams);


                    //if (parameters.Length == 0) {
                    //    parameters = this.parameters;
                    //}

                    // check if parameters are null, and add default values
                    //methodCache.DynamicInvoke(parameters);
                    //method.Invoke(component, parameters);
                }
                else {
                    //method.Invoke(component, null);
                }

                return true;
            }
        }
    }
}
