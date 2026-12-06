using System;
using UnityEngine;

namespace He.Core
{
    /// <summary>
    /// Centralized lifecycle coordinator that safely resets static state across Unity's
    /// Fast Enter Play Mode (Disabled Domain Reload) and tracks application shutdown.
    /// </summary>
    public static class CoreLifecycle
    {
        private static bool s_IsQuitting;
        private static bool s_QuittingHooked;

        /// <summary>
        /// True once <see cref="Application.quitting"/> has been raised for the current session.
        /// </summary>
        public static bool IsQuitting => s_IsQuitting;

        /// <summary>
        /// Fired during <see cref="RuntimeInitializeLoadType.SubsystemRegistration"/> so generic
        /// static containers can release stale references when Domain Reload is disabled.
        /// </summary>
        public static event Action OnSubsystemReset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeOnSubsystemRegistration()
        {
            ResetRuntimeState();

            if (!s_QuittingHooked)
            {
                Application.quitting += HandleApplicationQuitting;
                s_QuittingHooked = true;
            }
        }

        private static void HandleApplicationQuitting()
        {
            s_IsQuitting = true;
        }

        /// <summary>
        /// Explicitly triggers a clean runtime state reset. Useful in unit tests or custom bootstraps.
        /// </summary>
        public static void ResetRuntimeState()
        {
            s_IsQuitting = false;
            OnSubsystemReset?.Invoke();
        }
    }
}
