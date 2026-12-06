using He.Core.Events;

namespace He.Core.Samples
{
    /// <summary>
    /// Example zero-GC value-type event dispatched over <see cref="EventBus{T}"/>.
    /// </summary>
    public readonly struct PlayerScoredEvent : IEvent
    {
        public readonly int Delta;
        public readonly int TotalScore;

        public PlayerScoredEvent(int delta, int totalScore)
        {
            Delta = delta;
            TotalScore = totalScore;
        }
    }
}
