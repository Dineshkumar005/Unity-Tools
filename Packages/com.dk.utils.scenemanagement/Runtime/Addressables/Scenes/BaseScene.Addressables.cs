#if HAS_ADDRESSABLES

using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Dk_Utils.SceneManagement
{
    [System.Serializable]
    public partial abstract class BaseScene
    {
        internal AsyncOperationHandle<SceneInstance> addressableHandle;
    }
}

#endif