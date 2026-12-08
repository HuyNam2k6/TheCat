using He.Core.Timers;
using UnityEngine;

namespace Ottershi.Gameplay.Conveyor
{
    public class ConveyorLane : MonoBehaviour
    {
        private const float DefaultHalfSpanX = 3.15f;
        private const float DefaultLaneSpacingY = 1.35f;
        private const float DefaultZigzagAmplitude = 0.35f;
        private const float DefaultZigzagCycles = 2f;
        private const float DefaultFogStart = 0.35f;
        private const float DefaultFogEnd = 0.65f;

        [SerializeField] private int laneIndex;
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform endPoint;
        [SerializeField] private GameObject warningIndicator;
        [SerializeField] private GameObject fogZoneVisual;
        [SerializeField] private float zigzagAmplitude = DefaultZigzagAmplitude;
        [SerializeField] private float zigzagCycles = DefaultZigzagCycles;
        [SerializeField, Range(0f, 1f)] private float fogStartProgress = DefaultFogStart;
        [SerializeField, Range(0f, 1f)] private float fogEndProgress = DefaultFogEnd;

        private CountdownTimer m_WarningTimer;
        private CountdownTimer m_SurgeTimer;
        private bool m_Initialized;

        public int LaneIndex => laneIndex;
        public bool IsForward { get; private set; } = true;
        public bool PendingNextForward { get; private set; } = true;
        public bool IsWarningReversal => m_WarningTimer != null && m_WarningTimer.IsRunning;
        public float WarningRemainingSeconds => IsWarningReversal ? m_WarningTimer.CurrentTime : 0f;
        public float BaseSecondsPerPlate { get; private set; } = 2f;
        public float SurgeSecondsPerPlate { get; private set; }
        public bool IsSurgeActive => m_SurgeTimer != null && m_SurgeTimer.IsRunning;
        public float SurgeRemainingSeconds => IsSurgeActive ? m_SurgeTimer.CurrentTime : 0f;
        public bool HasZigzag { get; private set; }
        public bool HasFog { get; private set; }
        public float FogStartProgress => fogStartProgress;
        public float FogEndProgress => fogEndProgress;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void Configure(
            int index,
            bool forward,
            float baseSecondsPerPlate,
            bool hasZigzag,
            bool hasFog)
        {
            EnsureInitialized();

            laneIndex = index;
            IsForward = forward;
            PendingNextForward = forward;
            BaseSecondsPerPlate = Mathf.Max(0.25f, baseSecondsPerPlate);
            HasZigzag = hasZigzag;
            HasFog = hasFog;

            m_WarningTimer.Stop();
            m_WarningTimer.Reset(0f);
            m_SurgeTimer.Stop();
            m_SurgeTimer.Reset(0f);
            SurgeSecondsPerPlate = 0f;

            SetWarningVisual(false);
            SetFogVisual(hasFog);
        }

        public void SetBaseSecondsPerPlate(float secondsPerPlate)
        {
            BaseSecondsPerPlate = Mathf.Max(0.25f, secondsPerPlate);
        }

        public float GetEffectiveSecondsPerPlate()
        {
            return IsSurgeActive && SurgeSecondsPerPlate > 0f
                ? SurgeSecondsPerPlate
                : BaseSecondsPerPlate;
        }

        public bool StartReversalWarning(float warningSeconds)
        {
            EnsureInitialized();

            PendingNextForward = !IsForward;
            if (warningSeconds <= 0f)
            {
                IsForward = PendingNextForward;
                SetWarningVisual(false);
                return PendingNextForward;
            }

            m_WarningTimer.Reset(warningSeconds);
            m_WarningTimer.Start();
            SetWarningVisual(true);
            return PendingNextForward;
        }

        public void StartSurge(float secondsPerPlate, float duration)
        {
            EnsureInitialized();

            SurgeSecondsPerPlate = Mathf.Max(0.25f, secondsPerPlate);
            if (duration <= 0f)
            {
                m_SurgeTimer.Stop();
                return;
            }

            m_SurgeTimer.Reset(duration);
            m_SurgeTimer.Start();
        }

        public void TickTimers(float deltaTime, out bool directionFlipped, out bool surgeEnded)
        {
            EnsureInitialized();
            directionFlipped = false;
            surgeEnded = false;

            if (deltaTime <= 0f)
            {
                return;
            }

            if (m_WarningTimer.IsRunning)
            {
                m_WarningTimer.Tick(deltaTime);
                if (m_WarningTimer.IsFinished)
                {
                    IsForward = PendingNextForward;
                    SetWarningVisual(false);
                    directionFlipped = true;
                }
            }

            if (m_SurgeTimer.IsRunning)
            {
                m_SurgeTimer.Tick(deltaTime);
                if (m_SurgeTimer.IsFinished)
                {
                    SurgeSecondsPerPlate = 0f;
                    surgeEnded = true;
                }
            }
        }

        public bool IsInFogZone(float normalizedProgress)
        {
            return HasFog && normalizedProgress >= fogStartProgress && normalizedProgress <= fogEndProgress;
        }

        public Vector3 EvaluateWorldPosition(float normalizedProgress)
        {
            float t = Mathf.Clamp01(normalizedProgress);
            Vector3 a;
            Vector3 b;

            if (startPoint != null && endPoint != null)
            {
                a = startPoint.position;
                b = endPoint.position;
            }
            else
            {
                float y = (1 - laneIndex) * DefaultLaneSpacingY + transform.position.y;
                a = new Vector3(-DefaultHalfSpanX, y, transform.position.z);
                b = new Vector3(DefaultHalfSpanX, y, transform.position.z);
            }

            Vector3 pos = Vector3.LerpUnclamped(a, b, t);
            if (HasZigzag)
            {
                pos.y += ComputeZigzagOffset(t, zigzagAmplitude, zigzagCycles);
            }

            return pos;
        }

        public static float ComputeZigzagOffset(float normalizedProgress, float amplitude, float cycles)
        {
            if (amplitude == 0f || cycles <= 0f)
            {
                return 0f;
            }

            float phase = Mathf.PingPong(normalizedProgress * cycles * 2f, 1f);
            return (phase * 2f - 1f) * amplitude;
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;
            m_WarningTimer = new CountdownTimer(0f, false, false);
            m_SurgeTimer = new CountdownTimer(0f, false, false);
        }

        private void SetWarningVisual(bool active)
        {
            if (warningIndicator != null)
            {
                warningIndicator.SetActive(active);
            }
        }

        private void SetFogVisual(bool active)
        {
            if (fogZoneVisual != null)
            {
                fogZoneVisual.SetActive(active);
            }
        }
    }
}
