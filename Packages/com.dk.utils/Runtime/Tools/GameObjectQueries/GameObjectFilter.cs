using UnityEngine;

namespace Dk_Utils.Tools.GameObjectQueries {

    [System.Serializable]
    public abstract class GameObjectFilter {

        public abstract bool IsValid(params GameObject[] gameObjects);
    }
}
