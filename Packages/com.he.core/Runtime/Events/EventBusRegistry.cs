using System;
using System.Collections.Generic;

namespace He.Core.Events
{
    /// <summary>
    /// Tracks active <see cref="EventBus{T}"/> instances without reflection assembly scanning,
    /// clearing all listeners automatically on domain/subsystem resets.
    /// </summary>
    public static class EventBusRegistry
    {
        private static readonly List<Action> s_ClearCallbacks = new(32);
        private static bool s_Hooked;

        public static int ActiveBusCount => s_ClearCallbacks.Count;

        internal static void RegisterBus(Action clearAction)
        {
            EnsureHooked();
            if (clearAction != null && !s_ClearCallbacks.Contains(clearAction))
            {
                s_ClearCallbacks.Add(clearAction);
            }
        }

        /// <summary>
        /// Clears all registered bindings across every instantiated <see cref="EventBus{T}"/>.
        /// </summary>
        public static void ClearAllBuses()
        {
            for (int i = 0; i < s_ClearCallbacks.Count; i++)
            {
                s_ClearCallbacks[i]?.Invoke();
            }
        }

        private static void EnsureHooked()
        {
            if (s_Hooked)
            {
                return;
            }

            CoreLifecycle.OnSubsystemReset += ClearAllBuses;
            s_Hooked = true;
        }
    }
}
