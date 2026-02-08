using UnityEngine;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class LayerFilter : ITriggerFilter2D, ITriggerFilter
    {
        [SerializeField]
        private LayerMask layerMask;

        public bool IsValid(GameObject gameObject, Collider other) {
            return (layerMask.value & (1 << other.gameObject.layer)) != 0;
        }

        public bool IsValid(GameObject gameObject, Collider2D other) {
            return (layerMask.value & (1 << other.gameObject.layer)) != 0;
        }
    }
}
