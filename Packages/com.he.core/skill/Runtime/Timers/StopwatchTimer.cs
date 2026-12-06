namespace He.Core.Timers
{
    /// <summary>
    /// Counts upward indefinitely while running.
    /// </summary>
    public sealed class StopwatchTimer : Timer
    {
        public override bool IsFinished => false;

        public StopwatchTimer(bool useUnscaledTime = false, bool autoRegister = true)
            : base(0f, useUnscaledTime, autoRegister)
        {
        }

        public override void Tick(float deltaTime)
        {
            if (IsRunning)
            {
                CurrentTime += deltaTime;
            }
        }

        public override void Reset()
        {
            CurrentTime = 0f;
        }
    }
}
