using Dk_Utils.EditorTools;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class TagFilter : ITriggerFilter2D, ITriggerFilter
    {
        [SerializeReference]
        [TagSelector, DisplayName("")]
        private string[] tags;

        public bool IsValid(GameObject gameObject, Collider other) {
            return tags?.Contains(other.tag) ?? true;
        }

        public bool IsValid(GameObject gameObject, Collider2D other) {
            return tags?.Contains(other.tag) ?? true;
        }
    }
}