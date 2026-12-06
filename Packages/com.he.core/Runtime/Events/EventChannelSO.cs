using System;
using System.Collections.Generic;
using UnityEngine;

namespace He.Core.Events
{
    /// <summary>
    /// Generic ScriptableObject event channel carrying a typed payload <typeparamref name="T"/>.
    /// Inherit with a concrete non-generic type to create Unity assets.
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        private readonly List<Action<T>> m_Listeners = new(8);
        private readonly List<Action<T>> m_InvocationBuffer = new(8);

        public int ListenerCount => m_Listeners.Count;
        public T LastValue { get; private set; }
        public bool HasBeenRaised { get; private set; }

        public void RegisterListener(Action<T> listener)
        {
            if (listener != null && !m_Listeners.Contains(listener))
            {
                m_Listeners.Add(listener);
            }
        }

        public void UnregisterListener(Action<T> listener)
        {
            if (listener != null)
            {
                m_Listeners.Remove(listener);
            }
        }

        public void Raise(T value)
        {
            LastValue = value;
            HasBeenRaised = true;

            if (m_Listeners.Count == 0)
            {
                return;
            }

            m_InvocationBuffer.Clear();
            m_InvocationBuffer.AddRange(m_Listeners);

            for (int i = 0; i < m_InvocationBuffer.Count; i++)
            {
                Action<T> listener = m_InvocationBuffer[i];
                if (m_Listeners.Contains(listener))
                {
                    listener.Invoke(value);
                }
            }

            m_InvocationBuffer.Clear();
        }

        public void ClearListeners()
        {
            m_Listeners.Clear();
            m_InvocationBuffer.Clear();
            HasBeenRaised = false;
            LastValue = default;
        }
    }
}
