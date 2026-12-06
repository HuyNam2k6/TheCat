namespace He.Core.StateMachines
{
    /// <summary>
    /// Contract for a single state inside a <see cref="StateMachine"/>.
    /// </summary>
    public interface IState
    {
        void OnEnter();
        void OnUpdate(float deltaTime);
        void OnFixedUpdate(float fixedDeltaTime);
        void OnExit();
    }
}
