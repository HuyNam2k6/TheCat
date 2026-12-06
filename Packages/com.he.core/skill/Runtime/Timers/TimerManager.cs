using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace He.Core.Timers
{
    /// <summary>
    /// PlayerLoop-integrated manager that updates all registered <see cref="Timer"/> instances
    /// without requiring any scene MonoBehaviour. Safe for mutation during tick callbacks and Domain Reload disabled.
    /// </summary>
    public static class TimerManager
    {
        private static readonly List<Timer> s_Timers = new(32);
        private static readonly List<Timer> s_PendingAdd = new(8);
        private static readonly List<Timer> s_PendingRemove = new(8);

        private static PlayerLoopSystem s_TimerSystem;
        private static bool s_LoopInstalled;
        private static bool s_IsIterating;

        public static int ActiveTimerCount => s_Timers.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void InitializePlayerLoop()
        {
            CoreLifecycle.OnSubsystemReset -= ClearAll;
            CoreLifecycle.OnSubsystemReset += ClearAll;

            if (s_LoopInstalled)
            {
                return;
            }

            PlayerLoopSystem currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();
            s_TimerSystem = new PlayerLoopSystem
            {
                type = typeof(TimerManager),
                updateDelegate = TickFromUnityLoop,
                subSystemList = null
            };

            if (!PlayerLoopUtils.InsertSystem<Update>(ref currentPlayerLoop, in s_TimerSystem, 0))
            {
                Debug.LogWarning("[TimerManager] Failed to register into Unity PlayerLoop.Update.");
                return;
            }

            PlayerLoop.SetPlayerLoop(currentPlayerLoop);
            s_LoopInstalled = true;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
#endif
        }

#if UNITY_EDITOR
        private static void HandlePlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
            {
                ClearAll();
                RemoveFromPlayerLoop();
            }
        }
#endif

        public static void RegisterTimer(Timer timer)
        {
            if (timer == null)
            {
                return;
            }

            if (s_IsIterating)
            {
                s_PendingRemove.Remove(timer);
                if (!s_PendingAdd.Contains(timer) && !s_Timers.Contains(timer))
                {
                    s_PendingAdd.Add(timer);
                }

                return;
            }

            if (!s_Timers.Contains(timer))
            {
                s_Timers.Add(timer);
            }
        }

        public static void DeregisterTimer(Timer timer)
        {
            if (timer == null)
            {
                return;
            }

            if (s_IsIterating)
            {
                s_PendingAdd.Remove(timer);
                if (!s_PendingRemove.Contains(timer))
                {
                    s_PendingRemove.Add(timer);
                }

                return;
            }

            s_Timers.Remove(timer);
        }

        /// <summary>
        /// Advances all registered timers by the specified delta values. Exposed publicly for deterministic testing.
        /// </summary>
        public static void UpdateTimers(float deltaTime, float unscaledDeltaTime)
        {
            if (s_Timers.Count == 0 && s_PendingAdd.Count == 0)
            {
                return;
            }

            FlushPendingChanges();

            s_IsIterating = true;
            try
            {
                for (int i = 0; i < s_Timers.Count; i++)
                {
                    Timer timer = s_Timers[i];
                    if (timer == null || !timer.IsRunning)
                    {
                        continue;
                    }

                    timer.Tick(timer.UseUnscaledTime ? unscaledDeltaTime : deltaTime);
                }
            }
            finally
            {
                s_IsIterating = false;
                FlushPendingChanges();
            }
        }

        public static void ClearAll()
        {
            s_Timers.Clear();
            s_PendingAdd.Clear();
            s_PendingRemove.Clear();
        }

        private static void TickFromUnityLoop()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            UpdateTimers(Time.deltaTime, Time.unscaledDeltaTime);
        }

        private static void FlushPendingChanges()
        {
            if (s_PendingRemove.Count > 0)
            {
                for (int i = 0; i < s_PendingRemove.Count; i++)
                {
                    s_Timers.Remove(s_PendingRemove[i]);
                }

                s_PendingRemove.Clear();
            }

            if (s_PendingAdd.Count > 0)
            {
                for (int i = 0; i < s_PendingAdd.Count; i++)
                {
                    Timer timer = s_PendingAdd[i];
                    if (!s_Timers.Contains(timer))
                    {
                        s_Timers.Add(timer);
                    }
                }

                s_PendingAdd.Clear();
            }
        }

        private static void RemoveFromPlayerLoop()
        {
            if (!s_LoopInstalled)
            {
                return;
            }

            PlayerLoopSystem currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();
            PlayerLoopUtils.RemoveSystem<Update>(ref currentPlayerLoop, in s_TimerSystem);
            PlayerLoop.SetPlayerLoop(currentPlayerLoop);
            s_LoopInstalled = false;
        }
    }
}
