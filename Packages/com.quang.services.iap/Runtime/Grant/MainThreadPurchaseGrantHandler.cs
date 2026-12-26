using System;
using System.Threading;
using System.Threading.Tasks;
using Quang.Base;

namespace Quang.IAP
{
    /// <summary>
    /// Runs a grant handler on a captured synchronization context (Unity's main thread).
    /// <see cref="PurchaseIntegrityService"/> awaits with <c>ConfigureAwait(false)</c>, so without this a grant that
    /// touches Unity objects or game state read by the main thread would run on a thread-pool thread.
    /// </summary>
    public sealed class MainThreadPurchaseGrantHandler : IPurchaseGrantHandler
    {
        private readonly IPurchaseGrantHandler inner;
        private readonly SynchronizationContext context;

        /// <param name="context">Usually <c>SynchronizationContext.Current</c> captured on the main thread.</param>
        public MainThreadPurchaseGrantHandler(IPurchaseGrantHandler inner, SynchronizationContext context)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public Task<PurchaseGrantStatus> GrantAsync(PurchaseGrantRequest request, CancellationToken token = default)
        {
            if (SynchronizationContext.Current == context)
                return inner.GrantAsync(request, token);

            var result = new TaskCompletionSource<PurchaseGrantStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
            context.Post(_ =>
            {
                try
                {
                    inner.GrantAsync(request, token).ContinueWith(task =>
                    {
                        if (task.IsFaulted) result.TrySetException(task.Exception.InnerExceptions);
                        else if (task.IsCanceled) result.TrySetCanceled();
                        else result.TrySetResult(task.Result);
                    }, TaskContinuationOptions.ExecuteSynchronously);
                }
                catch (Exception ex)
                {
                    result.TrySetException(ex);
                }
            }, null);
            return result.Task;
        }
    }
}
