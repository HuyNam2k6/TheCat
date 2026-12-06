using System;
using System.Collections.Generic;
using UnityEngine.LowLevel;

namespace He.Core.Timers
{
    /// <summary>
    /// Helper utilities for inserting and removing custom subsystems inside Unity's native <see cref="PlayerLoop"/>.
    /// </summary>
    public static class PlayerLoopUtils
    {
        /// <summary>
        /// Inserts <paramref name="systemToInsert"/> inside the subsystem of type <typeparamref name="T"/> at <paramref name="index"/>.
        /// Prevents duplicate insertions of systems with the same <see cref="PlayerLoopSystem.type"/>.
        /// </summary>
        public static bool InsertSystem<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToInsert, int index)
        {
            if (loop.type == typeof(T))
            {
                var list = new List<PlayerLoopSystem>();
                if (loop.subSystemList != null)
                {
                    for (int i = 0; i < loop.subSystemList.Length; i++)
                    {
                        if (loop.subSystemList[i].type == systemToInsert.type)
                        {
                            return true;
                        }

                        list.Add(loop.subSystemList[i]);
                    }
                }

                int clampedIndex = Math.Clamp(index, 0, list.Count);
                list.Insert(clampedIndex, systemToInsert);
                loop.subSystemList = list.ToArray();
                return true;
            }

            return HandleSubSystemLoopForInsert<T>(ref loop, in systemToInsert, index);
        }

        /// <summary>
        /// Removes every subsystem matching <paramref name="systemToRemove"/>'s type inside <typeparamref name="T"/>.
        /// </summary>
        public static void RemoveSystem<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToRemove)
        {
            if (loop.subSystemList == null)
            {
                return;
            }

            if (loop.type == typeof(T))
            {
                var list = new List<PlayerLoopSystem>(loop.subSystemList.Length);
                for (int i = 0; i < loop.subSystemList.Length; i++)
                {
                    PlayerLoopSystem current = loop.subSystemList[i];
                    if (current.type == systemToRemove.type && current.updateDelegate == systemToRemove.updateDelegate)
                    {
                        continue;
                    }

                    list.Add(current);
                }

                loop.subSystemList = list.ToArray();
                return;
            }

            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                RemoveSystem<T>(ref loop.subSystemList[i], in systemToRemove);
            }
        }

        private static bool HandleSubSystemLoopForInsert<T>(ref PlayerLoopSystem loop, in PlayerLoopSystem systemToInsert, int index)
        {
            if (loop.subSystemList == null)
            {
                return false;
            }

            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (InsertSystem<T>(ref loop.subSystemList[i], in systemToInsert, index))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
