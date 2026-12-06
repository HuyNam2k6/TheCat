using UnityEngine;
using UnityEngine.Events;

namespace He.Core.Events
{
    /// <summary>
    /// Base component bridging a typed <see cref="EventChannelSO{T}"/> to an Inspector <see cref="UnityEvent{T}"/>.
    /// </summary>
    public abstract class GameEventListener<T, TChannel> : MonoBehaviour
        where TChannel : EventChannelSO<T>
    {
        [SerializeField] private TChannel channel;
        [SerializeField] private UnityEvent<T> onEventRaised;

        private void OnEnable()
        {
            if (channel != null)
            {
                channel.RegisterListener(HandleEventRaised);
            }
        }

        private void OnDisable()
        {
            if (channel != null)
            {
                channel.UnregisterListener(HandleEventRaised);
            }
        }

        private void HandleEventRaised(T value)
        {
            onEventRaised?.Invoke(value);
        }
    }
}
