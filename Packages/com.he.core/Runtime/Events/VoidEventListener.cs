using UnityEngine;
using UnityEngine.Events;

namespace He.Core.Events
{
    /// <summary>
    /// Scene component bridging a <see cref="VoidEventChannelSO"/> asset to an Inspector <see cref="UnityEvent"/>.
    /// </summary>
    [AddComponentMenu("He Core/Events/Void Event Listener")]
    public class VoidEventListener : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO channel;
        [SerializeField] private UnityEvent onEventRaised;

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

        private void HandleEventRaised()
        {
            onEventRaised?.Invoke();
        }
    }
}
