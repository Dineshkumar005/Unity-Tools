#if HAS_ADDRESSABLES

using UnityEngine.ResourceManagement.AsyncOperations;

namespace Dk_Utils.SceneManagement {
    public partial class SceneLoadHandle {
        public DownloadStatus downloadStatus { get; internal set; }
    }
}

#endif