using UnityEngine;

namespace Dk_Utils.Tools.GameObjectQueries {

    [System.Serializable]
    public class LayerFilter : GameObjectFilter {

        [SerializeField]
        private LayerMask layerMask;

        public override bool IsValid(params GameObject[] gameObjects) {
            return (layerMask.value & (1 << gameObjects[0].layer)) != 0;
        }
    }
}
