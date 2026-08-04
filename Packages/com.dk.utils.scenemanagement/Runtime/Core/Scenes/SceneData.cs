using Dk_Utils.Attributes;
using UnityEngine;

namespace Dk_Utils.SceneManagement {

    [System.Serializable]
    internal partial class SceneData {
#if UNITY_EDITOR
        [SerializeField, ReadOnly] internal UnityEditor.SceneAsset sceneAsset;
#endif

        [HideInInspector] public string guid;
        [HideInInspector] public string name;
        [HideInInspector] public int buildIndex;
        [HideInInspector] public string path;
    }
}
