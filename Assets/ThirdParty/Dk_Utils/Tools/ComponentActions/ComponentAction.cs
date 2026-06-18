using Dk_Utils.Attributes;
using Dk_Utils.Extensions;
using Dk_Utils.Tools.GameObjectQueries;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {

    [Serializable]
    public partial class ComponentAction {

        public enum ComponentSource {
            Self,
            Parent,
            Children,
            Custom
        }

        private static Dictionary<string, Type> typeCache = new();

        [Header("Source")]
        [SerializeReference, GenericList] protected List<GameObjectFilter> filters = new List<GameObjectFilter>();
        [SerializeReference, GenericList] protected List<IComponentSource> sources = new List<IComponentSource>();

        [Header("Action")]
        [SerializeField] private string methodDisplayName;
        [SerializeField, SelectType(typeof(Component))] private string componentName;
        [SerializeReference] internal List<IParameter> parametersList = new List<IParameter>();

        [SerializeField, HideInInspector] private string methodName;
        [SerializeField, HideInInspector] private string methodID;

        private Executor executor;
        protected readonly HashSet<Component> componentsBuffer = new();
        protected readonly HashSet<Component> removeBuffer = new();

        public virtual bool Initialize() {
            executor = executor ?? Utility.Build(this);

            if(sources.Count == 0) {
                sources.Add(new GameObjectSource());
            }

            return executor != null;
        }


        public virtual bool Execute(GameObject gameObject) {
            if (executor == null) {
                if (!Initialize()) {
                    Debug.LogError("Action not initialized.");
                    return false;
                }
            }

            // validate params

            UpdateSources(gameObject);
            ValidateSources();
            ExecuteActions();
            return componentsBuffer.Count > 0;
        }

        protected virtual void UpdateSources(GameObject gameObject) {
            componentsBuffer.Clear();
            foreach (var source in sources) {
                source.GetComponents(gameObject, executor.componentType, componentsBuffer);
            }
        }

        protected virtual void ValidateSources() {
            removeBuffer.Clear();

            foreach(var component in componentsBuffer) {
                foreach(var filter in filters) {
                    if (!filter.IsValid(component.gameObject)) {
                        removeBuffer.Add(component);
                        break;
                    }
                }
            }

            foreach(var component in removeBuffer) {
                componentsBuffer.Remove(component);
            }
        }

        private void ExecuteActions() {
            foreach(var component in componentsBuffer) {
                executor.Execute(component);
            }
        }
    }
}
