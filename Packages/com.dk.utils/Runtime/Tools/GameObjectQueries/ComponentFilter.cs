using Dk_Utils.Attributes;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools.GameObjectQueries {

    [System.Serializable]
    public class ComponentFilter : GameObjectFilter {

        [SelectType(SelectTypeAttribute.NameType.FullName, typeof(Component))]
        [SerializeField]
        private List<string> componentTypes = new List<string>();

        public override bool IsValid(params GameObject[] gameObjects) {
            foreach (var component in componentTypes) {
                if (!gameObjects[0].GetComponent(component)) {
                    return false;
                }
            }
            return true;
        }
    }
}