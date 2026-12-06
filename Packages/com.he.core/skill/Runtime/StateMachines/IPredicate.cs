namespace He.Core.StateMachines
{
    /// <summary>
    /// Evaluates whether a state transition condition is currently satisfied.
    /// </summary>
    public interface IPredicate
    {
        bool Evaluate();
    }
}
