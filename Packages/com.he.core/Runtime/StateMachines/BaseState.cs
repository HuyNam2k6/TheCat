namespace He.Core.StateMachines
{
    /// <summary>
    /// Optional convenience base class implementing <see cref="IState"/> with empty virtual hooks.
    /// </summary>
    public abstract class BaseState : IState
    {
        public virtual void OnEnter() { }
        public virtual void OnUpdate(float deltaTime) { }
        public virtual void OnFixedUpdate(float fixedDeltaTime) { }
        public virtual void OnExit() { }
    }
}
