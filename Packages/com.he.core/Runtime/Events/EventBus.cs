using System.Collections.Generic;

namespace He.Core.Events
{
    /// <summary>
    /// High-performance, re-entrancy-safe, zero-GC static event bus per event type <typeparamref name="T"/>.
    /// Uses pooled snapshot buffers so listeners may safely register or deregister during <see cref="Raise"/>.
    /// </summary>
    public static class EventBus<T> where T : IEvent
    {
        private static readonly HashSet<IEventBinding<T>> s_Bindings = new();
        private static readonly Stack<List<IEventBinding<T>>> s_SnapshotPool = new(4);
        private static bool s_RegisteredInRegistry;

        public static int BindingCount => s_Bindings.Count;

        private static void EnsureRegistered()
        {
            if (s_RegisteredInRegistry)
            {
                return;
            }

            EventBusRegistry.RegisterBus(Clear);
            s_RegisteredInRegistry = true;
        }

        public static void Register(IEventBinding<T> binding)
        {
            if (binding == null)
            {
                return;
            }

            EnsureRegistered();
            s_Bindings.Add(binding);
        }

        public static void Deregister(IEventBinding<T> binding)
        {
            if (binding == null)
            {
                return;
            }

            s_Bindings.Remove(binding);
        }

        public static void Raise(T @event)
        {
            if (s_Bindings.Count == 0)
            {
                return;
            }

            List<IEventBinding<T>> snapshot = s_SnapshotPool.Count > 0
                ? s_SnapshotPool.Pop()
                : new List<IEventBinding<T>>(s_Bindings.Count);

            try
            {
                foreach (IEventBinding<T> binding in s_Bindings)
                {
                    snapshot.Add(binding);
                }

                for (int i = 0; i < snapshot.Count; i++)
                {
                    IEventBinding<T> binding = snapshot[i];
                    if (!s_Bindings.Contains(binding))
                    {
                        continue;
                    }

                    binding.OnEvent?.Invoke(@event);
                    binding.OnEventNoArgs?.Invoke();
                }
            }
            finally
            {
                snapshot.Clear();
                s_SnapshotPool.Push(snapshot);
            }
        }

        public static void Clear()
        {
            s_Bindings.Clear();
        }
    }
}
