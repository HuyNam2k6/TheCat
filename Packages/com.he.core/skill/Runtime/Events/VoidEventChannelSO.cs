using System;
using System.Collections.Generic;
using UnityEngine;

namespace He.Core.Events
{
    /// <summary>
    /// Parameterless ScriptableObject event channel for decoupled scene/prefab communication.
    /// </summary>
    [CreateAssetMenu(fileName = "VoidEventChannel", menuName = "He Core/Events/Void Event Channel")]
    public class VoidEventChannelSO : ScriptableObject
    {
        private readonly List<Action> m_Listeners = new(8);
        private readonly List<Action> m_InvocationBuffer = new(8);

        public int ListenerCount => m_Listeners.Count;

        public void RegisterListener(Action listener)
        {
            if (listener != null && !m_Listeners.Contains(listener))
            {
                m_Listeners.Add(listener);
            }
        }

        public void UnregisterListener(Action listener)
        {
            if (listener != null)
            {
                m_Listeners.Remove(listener);
            }
        }

        public void Raise()
        {
            if (m_Listeners.Count == 0)
            {
                return;
            }

            m_InvocationBuffer.Clear();
            m_InvocationBuffer.AddRange(m_Listeners);

            for (int i = 0; i < m_InvocationBuffer.Count; i++)
            {
                Action listener = m_InvocationBuffer[i];
                if (m_Listeners.Contains(listener))
                {
                    listener.Invoke();
                }
            }

            m_InvocationBuffer.Clear();
        }

        public void ClearListeners()
        {
            m_Listeners.Clear();
            m_InvocationBuffer.Clear();
        }
    }
}
