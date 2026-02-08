using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Dk_Utils.SceneManagement
{
    public class SceneLoadHandle
    {
        public BaseScene scene { get; internal set; }

        public Action<bool> onLoad { get; set; }
        public Action onActivate { get; set; }
        public Action<bool> onComplete { get; set; }

        //internal int _priority;
        //public int priority
        //{
        //    get => _priority;
        //    set
        //    {
        //        if(_priority != value){
        //            _priority = value;
        //            onPriorityValueChange?.Invoke(value);
        //        }
        //    }
        //}

        //internal Action<int> onPriorityValueChange;

        internal TaskCompletionSource<SceneLoadHandle> _tcs = new();
        public Task<SceneLoadHandle> Task => _tcs.Task;


        public DownloadStatus downloadStatus { get; internal set; }


        public float progress { get; internal set; }
        public bool isDone { get; internal set; }
        public bool allowSceneActivation { get; set; }
        public bool isFailed { get; internal set; }

        internal void RaiseOnLoad(bool success) {
            onLoad?.Invoke(success);
            if (!success)
                onComplete?.Invoke(false);
        }
        internal void RaiseOnActivate()
        {
            onActivate?.Invoke();
            onComplete?.Invoke(true);
        }
            

        public TaskAwaiter<SceneLoadHandle> GetAwaiter()
        {
            return Task.GetAwaiter();
        }


        public SceneLoadHandle(BaseScene scene, Action<bool> onComplete = null)
        {
            this.scene = scene;
            this.onComplete = onComplete;
        }


        internal void Complete() => _tcs.TrySetResult(this);
        internal void Fail() => _tcs.TrySetCanceled();
    }
}
