using UnityEngine;
#if !LEGATO_NATIVE_POLYGLOT
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace SiraLocalizer.Utilities
{
    internal static class GetAwaiterExtensions
    {
        public static AsyncOperationAwaiter<T> GetAwaiter<T>(this T asyncOperation) where T : AsyncOperation => new(asyncOperation);

#if !LEGATO_NATIVE_POLYGLOT
        public static AsyncOperationHandleAwaiter<T> GetAwaiter<T>(this AsyncOperationHandle<T> asyncOperation) => new(asyncOperation);
#endif
    }
}
