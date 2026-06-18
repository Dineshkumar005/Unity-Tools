
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {

    [System.Serializable]
    public class GameObjectSource : IComponentSource {

        public enum SourceType {
            Transform,
            Children,
            Parent
        }


        [SerializeField] private GameObject source;
        public SourceType sourceType;
        private Component cachedComponent;

        private Component GetComponent(GameObject source, Type componentType) {
            switch (sourceType) {
                case SourceType.Transform:
                    return source.GetComponent(componentType);
                case SourceType.Parent:
                    return source.GetComponentInParent(componentType, true);
                case SourceType.Children:
                    return source.GetComponentInChildren(componentType, true);
                default:
                    return null;
            }
        }

        public void GetComponents(GameObject rootSource, Type componentType, HashSet<Component> components) {
            if (source != null) {
                rootSource = source;
            }

            if (cachedComponent && cachedComponent.gameObject == source) {
                components.Add(cachedComponent);
                return;
            }

            cachedComponent = GetComponent(rootSource, componentType);
            components.Add(cachedComponent);
        }
    }
}
