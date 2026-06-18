using Dk_Utils.Attributes;
using UnityEngine;

namespace Dk_Utils.Tools.GameObjectQueries {

    [System.Serializable]
    public class TagFilter : GameObjectFilter {

        [SerializeField]
        [TagSelector, DisplayName("")]
        private string[] tags;

        public override bool IsValid(params GameObject[] gameObjects) {
            foreach (var tag in tags) {
                if (tag == gameObjects[0].tag) {
                    return true;
                }
            }

            return false;
        }
    }
}
