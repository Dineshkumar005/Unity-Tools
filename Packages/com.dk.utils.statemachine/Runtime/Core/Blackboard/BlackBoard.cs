using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    [System.Serializable]
    public class BlackBoard {
        public const string GAMEOBJECT_VARIABLE_NAME = "Gameobject";

        [SerializeReference]
        internal List<IVariable> variables = new();

        private Dictionary<string, IVariable> variablesMap = new Dictionary<string, IVariable>();

        private BlackBoard Shared;

        public GameObject GameObject {
            get {
                if (variablesMap.TryGetValue(GAMEOBJECT_VARIABLE_NAME, out var prop))
                    return prop.GetValue<GameObject>();

                if (Shared != null && Shared.TryGetSharedVariable(GAMEOBJECT_VARIABLE_NAME, out prop))
                    return prop.GetValue<GameObject>();

                return null;
            }
        }

        public BlackboardResolver resolver { get; private set; }


        public virtual void Initialize() {
            if (variables == null) {
                return;
            }

            variablesMap = variablesMap ?? new Dictionary<string, IVariable>();
            foreach (var variable in variables) {
                if (variable != null) {
                    variablesMap.TryAdd(variable.Name, variable);
                }
            }

            resolver = new BlackboardResolver(this);
        }


        public void ResolveVariableReference<T>(BlackBoardVariableRef<T> reference, bool includesShared = true) {
            if (variablesMap.TryGetValue(reference.RequestedName, out IVariable variable) && CheckVariableType<T>(variable)) {
                reference.SetVariable(variable);
                return;
            }

            if (includesShared && Shared != null && Shared.TryGetSharedVariable(reference.RequestedName, out variable) && CheckVariableType<T>(variable)) {
                reference.SetVariable(variable, variable.Visibility != VariableAccess.Exposed);
                return;
            }

            T initialValue = reference.defaultValue ?? default(T);
            variable = new BlackBoardVariable<T>(reference.RequestedName, initialValue, VariableAccess.Exposed);
            variable.Initialize();
            variablesMap[reference.RequestedName] = variable;
            reference.SetVariable(variable);

#if UNITY_EDITOR
            variables.Add(variable);

            if (!Application.isPlaying) {
                variablesMap.Clear();
            }
#endif
        }

        //public void ResolveVariable(IVariableReference reference) {
        //    if (propertiesMap.TryGetValue(reference.GetName(), out IVariable variable)) {
        //        if (reference.GetValueType().IsAssignableFrom(variable.VariableType)) {
        //            reference.SetVariable(variable);
        //            return;
        //        }
        //    }

        //    variable = Activator.CreateInstance(typeof(Variable<>).MakeGenericType(reference.GetValueType()), new object[] {reference.GetName()}) as IVariable;
        //    variable.Initialize();
        //    propertiesMap[reference.GetName()] = variable;
        //    reference.SetVariable(variable);
        //}


        public T GetValue<T>(string name, bool includesShared = true) {
            if (variablesMap.TryGetValue(name, out IVariable variable) && CheckVariableType<T>(variable)) {
                return variable.GetValue<T>();
            }

            if (includesShared && Shared != null && Shared.TryGetSharedVariable(name, out variable) && CheckVariableType<T>(variable)) {
                return variable.GetValue<T>();
            }

            return default(T);
        }

        public object GetValueAsObject(string name, bool includesShared = true) {
            if (variablesMap.TryGetValue(name, out IVariable variable)) {
                return variable.GetObjectValue();
            }

            if (includesShared && Shared != null && Shared.TryGetSharedVariable(name, out variable)) {
                return variable.GetObjectValue();
            }

            return null;
        }

        public bool TryGetValue<T>(string name, out T value, bool includesShared = true) {
            if (variablesMap.TryGetValue(name, out IVariable variable) && CheckVariableType<T>(variable)) {
                value = variable.GetValue<T>();
                return true;
            }

            if (includesShared && Shared != null && Shared.TryGetSharedVariable(name, out variable) && CheckVariableType<T>(variable)) {
                value = variable.GetValue<T>();
                return true;
            }

            value = default(T);
            return false;
        }

        protected bool CheckVariableType<T>(IVariable variable) {
            return typeof(T).IsAssignableFrom(variable.VariableType);
        }

        public void BindVariable<T>(BlackBoardVariableRef<T> reference, bool includesShared = true) {
            if (variablesMap.TryGetValue(reference.RequestedName, out IVariable variable)
                && CheckVariableType<T>(variable)) {
                reference.SetVariable(variable);
                return;
            }

            if (includesShared && Shared != null && Shared.TryGetSharedVariable(reference.RequestedName, out variable) && CheckVariableType<T>(variable)) {
                reference.SetVariable(variable, variable.Visibility != VariableAccess.Exposed);
                return;
            }
        }

        public bool TrySetVariable<T>(string name, T value) {
            if (variablesMap.TryGetValue(name, out var variable)) {
                if (!CheckVariableType<T>(variable))
                    return false;

                variable.SetValue(value);
                return true;
            }

            if (Shared != null)
                return Shared.TrySetVariable(name, value);

            return false;
        }

        public bool TrySetVariableUnSafe<T>(string name, T value) {
            if (variablesMap.TryGetValue(name, out var variable)) {
                variable.SetValue(value);
                return true;
            }

            if (Shared != null)
                return Shared.TrySetVariable(name, value);

            return false;
        }


        public void AddVariable(string name, IVariable variable) {
            if (variable == null) {
                Debug.LogError("Cannot add null variable to BlackBoard.");
            }

            variable.Initialize();

            //if (propertiesMap.ContainsKey(name)) {
            //    Debug.LogWarning($"Variable '{name}' already exists in BlackBoard. Overwriting existing value.");
            //    return;
            //}

            variablesMap[name] = variable;

#if UNITY_EDITOR
            variables.Add(variable);
#endif
        }

        public void AddVariable<T>(string name, T value) {
            var variable = GetVariable<T>(name);
            if (variable != null) {
                variable.SetValue(value);
                return;
            }

            variable = new BlackBoardVariable<T>(name, value);
            variablesMap[name] = variable;

            variable.Initialize();

#if UNITY_EDITOR
            variables.Add(variable);
#endif
            return;
        }

        protected IVariable GetVariable<T>(string name) {
            if (variablesMap.TryGetValue(name, out var variable)) {
                if (typeof(T) == variable.VariableType) {
                    return variable;
                }
            }
            return null;
        }


        protected bool TryGetSharedVariable(string name, out IVariable variable) {
            if (variablesMap.TryGetValue(name, out variable)) {
                if (variable.Visibility != VariableAccess.Private) {
                    return true;
                }
            }

            if (Shared != null) {
                return Shared.TryGetSharedVariable(name, out variable);
            }

            variable = null;
            return false;
        }

        public void SetShared(BlackBoard parent) {
            if (parent == this) {
                Debug.LogError("Blackboard cannot share itself!");
                return;
            }
            Shared = parent;
        }


        public virtual BlackBoard Clone() {
            Initialize();

            var clone = new BlackBoard();
            clone.variablesMap = new();

            foreach (var variable in variablesMap.Values) {
                clone.variablesMap[variable.Name] = variable.Clone() as IVariable;

#if UNITY_EDITOR
                clone.variables.Add(clone.variablesMap[variable.Name]);
#endif
            }


            clone.Shared = Shared;
            return clone;
        }

        public HashSet<string> GetAllVariablesNameList() {
            HashSet<string> names = new HashSet<string>();
            AddAllVariablesNamesToList(names);
            return names;
        }

        private void AddAllVariablesNamesToList(HashSet<string> names) {
            if (Shared != null) {
                Shared.AddAllVariablesNamesToList(names);
            }

            foreach (var variable in variablesMap) {
                names.Add(variable.Key);
            }
        }
    }
}