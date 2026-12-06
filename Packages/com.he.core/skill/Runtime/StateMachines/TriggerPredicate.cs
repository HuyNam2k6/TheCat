namespace He.Core.StateMachines
{
    /// <summary>
    /// One-shot impulse predicate that returns true once after <see cref="Trigger"/> is called,
    /// then automatically resets to false. Ideal for input presses, hit reactions, and event-driven transitions.
    /// </summary>
    public sealed class TriggerPredicate : IPredicate
    {
        private bool m_Triggered;

        public bool IsPending => m_Triggered;

        public void Trigger() => m_Triggered = true;

        public void Reset() => m_Triggered = false;

        public bool Evaluate()
        {
            if (!m_Triggered)
            {
                return false;
            }

            m_Triggered = false;
            return true;
        }
    }
}
