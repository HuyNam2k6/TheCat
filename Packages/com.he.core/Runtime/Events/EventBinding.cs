using System;

namespace He.Core.Events
{
    public interface IEventBinding<T> where T : IEvent
    {
        Action<T> OnEvent { get; set; }
        Action OnEventNoArgs { get; set; }
    }

    /// <summary>
    /// Reusable subscription token for <see cref="EventBus{T}"/>.
    /// Cache this instance as a field and register/deregister it in OnEnable/OnDisable.
    /// </summary>
    public sealed class EventBinding<T> : IEventBinding<T> where T : IEvent
    {
        private Action<T> m_OnEvent;
        private Action m_OnEventNoArgs;

        Action<T> IEventBinding<T>.OnEvent
        {
            get => m_OnEvent;
            set => m_OnEvent = value;
        }

        Action IEventBinding<T>.OnEventNoArgs
        {
            get => m_OnEventNoArgs;
            set => m_OnEventNoArgs = value;
        }

        public EventBinding(Action<T> onEvent)
        {
            m_OnEvent = onEvent;
        }

        public EventBinding(Action onEventNoArgs)
        {
            m_OnEventNoArgs = onEventNoArgs;
        }

        public void Add(Action<T> onEvent) => m_OnEvent += onEvent;
        public void Remove(Action<T> onEvent) => m_OnEvent -= onEvent;
        public void Add(Action onEventNoArgs) => m_OnEventNoArgs += onEventNoArgs;
        public void Remove(Action onEventNoArgs) => m_OnEventNoArgs -= onEventNoArgs;
    }
}
