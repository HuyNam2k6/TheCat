using System;

namespace He.Core.Timers
{
    /// <summary>
    /// Fires <see cref="OnTick"/> at a fixed frequency (ticks per second) with drift compensation.
    /// Ideal for damage-over-time, health regeneration, or periodic AI polling.
    /// </summary>
    public sealed class FrequencyTimer : Timer
    {
        private float m_TimeThreshold;

        public float TicksPerSecond { get; private set; }
        public override bool IsFinished => !IsRunning;

        public event Action OnTick;

        public FrequencyTimer(float ticksPerSecond, bool useUnscaledTime = false, bool autoRegister = true)
            : base(0f, useUnscaledTime, autoRegister)
        {
            SetFrequency(ticksPerSecond);
        }

        public void SetFrequency(float ticksPerSecond)
        {
            if (ticksPerSecond <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), "Frequency must be greater than zero.");
            }

            TicksPerSecond = ticksPerSecond;
            m_TimeThreshold = 1f / ticksPerSecond;
        }

        public override void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            CurrentTime += deltaTime;
            while (IsRunning && CurrentTime >= m_TimeThreshold)
            {
                CurrentTime -= m_TimeThreshold;
                OnTick?.Invoke();
            }
        }

        public override void Reset()
        {
            CurrentTime = 0f;
        }

        public override void Reset(float newTicksPerSecond)
        {
            SetFrequency(newTicksPerSecond);
            Reset();
        }
    }
}
