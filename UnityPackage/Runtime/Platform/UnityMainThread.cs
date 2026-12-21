using System.Threading;
using UnityEngine;

namespace reromanlee.MarchingSquares.Platform
{
    internal static class UnityMainThread
    {
        private static int _threadId = -1;

        public static bool IsCurrent
        {
            get
            {
                return Thread.CurrentThread.ManagedThreadId == Volatile.Read(ref _threadId);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void CaptureOnSubsystemRegistration()
        {
            Capture();
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void CaptureOnEditorLoad()
        {
            Capture();
        }
#endif

        internal static void Capture()
        {
            Volatile.Write(ref _threadId, Thread.CurrentThread.ManagedThreadId);
        }
    }
}
