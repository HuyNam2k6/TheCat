using System;

namespace He.Core.Timers
{
    /// <summary>
    /// Base class for frame-independent, zero-GC timers driven by <see cref="TimerManager"/> or manual <see cref="Tick"/>.
    /// </summary>
    public abstract class Timer : IDisposable
    {
        private readonly bool m_AutoRegister;
        private bool m_Disposed;

        public float CurrentTime { get; protected set; }
        public float InitialTime { get; protected set; }
        public bool IsRunning { get; protected set; }
        public bool UseUnscaledTime { get; set; }

        public abstract bool IsFinished { get; }
        public float Progress => InitialTime > 0f ? Math.Clamp(CurrentTime / InitialTime, 0f, 1f) : 0f;

        public event Action OnTimerStart;
        public event Action OnTimerStop;

        protected Timer(float initialTime, bool useUnscaledTime = false, bool autoRegister = true)
        {
            InitialTime = initialTime;
            UseUnscaledTime = useUnscaledTime;
            m_AutoRegister = autoRegister;
        }

        public virtual void Start()
        {
            CurrentTime = InitialTime;
            if (!IsRunning)
            {
                IsRunning = true;
                if (m_AutoRegister)
                {
                    TimerManager.RegisterTimer(this);
                }

                OnTimerStart?.Invoke();
            }
        }

        public virtual void Stop()
        {
            if (IsRunning)
            {
                IsRunning = false;
                if (m_AutoRegister)
                {
                    TimerManager.DeregisterTimer(this);
                }

                OnTimerStop?.Invoke();
            }
        }

        public void Pause() => IsRunning = false;

        public void Resume()
        {
            if (!IsFinished)
            {
                IsRunning = true;
                if (m_AutoRegister)
                {
                    TimerManager.RegisterTimer(this);
                }
            }
        }

        public virtual void Reset()
        {
            CurrentTime = InitialTime;
        }

        public virtual void Reset(float newTime)
        {
            InitialTime = newTime;
            Reset();
        }

        public abstract void Tick(float deltaTime);

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            IsRunning = false;
            if (m_AutoRegister)
            {
                TimerManager.DeregisterTimer(this);
            }
        }
    }
}
