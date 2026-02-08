using Dk_Utils.EditorTools;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class ComponentFilter : ITriggerFilter2D, ITriggerFilter
    {
        [DisplayName(""), SelectTypeAttribute(typeof(Component))]
        [SerializeField]
        private List<string> componentTypes;
        public bool IsValid(GameObject gameObject, Collider other) {
            foreach (var component in componentTypes) {
                if (other.GetComponent(component) != null) {
                    return true;
                }
            }
            return false;
        }

        public bool IsValid(GameObject gameObject, Collider2D other) {
            foreach (var component in componentTypes) {
                if (other.GetComponent(component) != null) {
                    return true;
                }
            }
            return false;
        }
    }
}
