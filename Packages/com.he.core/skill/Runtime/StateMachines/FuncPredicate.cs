using System;

namespace He.Core.StateMachines
{
    /// <summary>
    /// Predicate backed by a <see cref="Func{Boolean}"/> delegate.
    /// </summary>
    public sealed class FuncPredicate : IPredicate
    {
        private readonly Func<bool> m_Predicate;

        public FuncPredicate(Func<bool> predicate)
        {
            m_Predicate = predicate ?? throw new ArgumentNullException(nameof(predicate));
        }

        public bool Evaluate() => m_Predicate.Invoke();
    }
}
