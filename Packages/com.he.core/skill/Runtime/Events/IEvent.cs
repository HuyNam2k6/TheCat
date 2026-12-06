namespace He.Core.Events
{
    /// <summary>
    /// Marker interface for payloads dispatched through <see cref="EventBus{T}"/>.
    /// Prefer implementing this on a <c>readonly struct</c> for zero-allocation event dispatch.
    /// </summary>
    public interface IEvent
    {
    }
}
