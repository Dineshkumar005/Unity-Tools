using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils
{
    public static class AsyncOperationExtensions
    {
         public static Task AsTask(this AsyncOperation asyncOp)
        {
            var tcs = new TaskCompletionSource<bool>();
            asyncOp.completed += _ => tcs.SetResult(true);
            return tcs.Task;
        }

        public static Task AsTask(this AsyncOperation asyncOp, IProgress<float> progress = null)
        {
            var tcs = new TaskCompletionSource<bool>();

            asyncOp.completed += _ => tcs.SetResult(true);

            // Report progress until complete
            Task.Run(async () =>
            {
                while (!asyncOp.isDone)
                {
                    progress?.Report(asyncOp.progress);
                    await Task.Yield();
                }
            });

            return tcs.Task;
        }

    }
}