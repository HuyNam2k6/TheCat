using System;

namespace He.Core.Timers
{
    /// <summary>
    /// Counts down from <see cref="Timer.InitialTime"/> to zero, invoking <see cref="Timer.OnTimerStop"/> upon completion.
    /// </summary>
    public sealed class CountdownTimer : Timer
    {
        public override bool IsFinished => CurrentTime <= 0f;

        /// <summary>
        /// Normalized elapsed progress (0 at start -> 1 when finished).
        /// </summary>
        public float ElapsedProgress => InitialTime > 0f ? Math.Clamp(1f - (CurrentTime / InitialTime), 0f, 1f) : 1f;

        public CountdownTimer(float durationSeconds, bool useUnscaledTime = false, bool autoRegister = true)
            : base(Math.Max(0f, durationSeconds), useUnscaledTime, autoRegister)
        {
            CurrentTime = InitialTime;
        }

        public override void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            if (CurrentTime > 0f)
            {
                CurrentTime -= deltaTime;
            }

            if (CurrentTime <= 0f)
            {
                CurrentTime = 0f;
                Stop();
            }
        }
    }
}
