using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.Timers;
using Ottershi.Core;
using Ottershi.Gameplay.Plates;
using UnityEngine;

namespace Ottershi.Gameplay.Conveyor
{
    public class ConveyorManager : MonoBehaviour, IConveyorController
    {
        public const float ReverseBoosterDuration = 3f;
        public const float FreezeBoosterDuration = 5f;
        public const float MagnifierBoosterDuration = 5f;
        public const float StutterMoveSeconds = 2f;
        public const float StutterPauseSeconds = 0.5f;
        public const float TransferProgressPoint = 0.5f;
        public const float DefaultBeltTransitMultiplier = 4f;

        [SerializeField] private ConveyorLane[] lanes = new ConveyorLane[PlateSpawner.MaxLanes];
        [SerializeField] private PlateSpawner plateSpawner;
        [SerializeField] private float beltTransitMultiplier = DefaultBeltTransitMultiplier;

        private EventBinding<BoosterActivatedEvent> m_BoosterBinding;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private EventBinding<BossActionEvent> m_BossBinding;

        private CountdownTimer m_ReverseTimer;
        private CountdownTimer m_FreezeTimer;
        private CountdownTimer m_MagnifierTimer;
        private CountdownTimer m_SpeedCycleTimer;
        private CountdownTimer m_AutoReverseTimer;

        private LevelRuntimeConfig m_Config;
        private int m_ActiveLaneCount = 1;
        private int m_SpeedCycleIndex;
        private int m_NextAutoReverseLane;
        private float m_StutterTimerElapsed;
        private bool m_IsStutterPaused;
        private bool m_IsPhasePaused;
        private bool m_HasConfig;
        private bool m_Initialized;

        public int ActiveLaneCount => m_ActiveLaneCount;
        public int ActivePlateCount => plateSpawner != null ? plateSpawner.ActiveCount : 0;
        public bool IsFrozen => m_FreezeTimer != null && m_FreezeTimer.IsRunning;
        public bool IsReversed => m_ReverseTimer != null && m_ReverseTimer.IsRunning;
        public bool IsMagnifierActive => m_MagnifierTimer != null && m_MagnifierTimer.IsRunning;
        public bool IsStutterPaused => m_IsStutterPaused;
        public bool IsPhasePaused => m_IsPhasePaused;
        public int CurrentSpeedCycleIndex => m_SpeedCycleIndex;
        public PlateSpawner Spawner => plateSpawner;
        public bool HasStressCondition => ComputeStressCondition();

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            ServiceLocator.Global.Register<IConveyorController>(this, overwrite: true);
            EventBus<BoosterActivatedEvent>.Register(m_BoosterBinding);
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            EventBus<BossActionEvent>.Register(m_BossBinding);
        }

        private void OnDisable()
        {
            if (m_BoosterBinding != null)
            {
                EventBus<BoosterActivatedEvent>.Deregister(m_BoosterBinding);
            }

            if (m_PhaseBinding != null)
            {
                EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            }

            if (m_BossBinding != null)
            {
                EventBus<BossActionEvent>.Deregister(m_BossBinding);
            }

            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<IConveyorController>();
            }
        }

        private void Update()
        {
            StepSimulation(Time.deltaTime);
        }

        public void ConfigureLevel(in LevelRuntimeConfig config)
        {
            EnsureInitialized();

            ClearAllPlates();
            m_Config = config;
            m_HasConfig = true;
            m_ActiveLaneCount = Mathf.Clamp(config.LaneCount, 1, PlateSpawner.MaxLanes);

            m_ReverseTimer.Stop();
            m_FreezeTimer.Stop();
            m_MagnifierTimer.Stop();
            plateSpawner.SetMagnifierActive(false);

            m_StutterTimerElapsed = 0f;
            m_IsStutterPaused = false;
            m_SpeedCycleIndex = 0;
            m_NextAutoReverseLane = 0;
            m_IsPhasePaused = false;

            bool hasZigzag = config.HasZigzag || config.PrimaryPattern == LanePattern.Zigzag;
            bool hasFog = config.HasFog || config.PrimaryPattern == LanePattern.Fog;
            float baseSpeed = Mathf.Max(0.25f, config.BaseSecondsPerPlate);

            for (int i = 0; i < PlateSpawner.MaxLanes; i++)
            {
                bool active = i < m_ActiveLaneCount;
                bool forward = GetConfigLaneForward(config, i);
                float laneBaseSpeed = GetAdjustedLaneSpeed(config.LevelNumber, i, baseSpeed);
                ConveyorLane lane = lanes[i];
                if (lane != null)
                {
                    lane.gameObject.SetActive(active);
                    lane.Configure(i, forward, laneBaseSpeed, hasZigzag, hasFog);
                }
            }

            plateSpawner.Configure(in config, m_ActiveLaneCount);
            for (int i = 0; i < m_ActiveLaneCount; i++)
            {
                if (lanes[i] != null)
                {
                    plateSpawner.SetLaneSpawnInterval(i, lanes[i].GetEffectiveSecondsPerPlate());
                }
            }

            if (config.HasVariableSpeed && config.SpeedCycleSeconds != null && config.SpeedCycleSeconds.Length > 0)
            {
                float stepDur = config.SpeedCycleStepDuration > 0f ? config.SpeedCycleStepDuration : 8f;
                ApplySpeedCycleStep(0);
                m_SpeedCycleTimer.Reset(stepDur);
                m_SpeedCycleTimer.Start();
            }
            else
            {
                m_SpeedCycleTimer.Stop();
            }

            if (config.AutoReverseIntervalSeconds > 0f && m_ActiveLaneCount > 0)
            {
                m_AutoReverseTimer.Reset(config.AutoReverseIntervalSeconds);
                m_AutoReverseTimer.Start();
            }
            else
            {
                m_AutoReverseTimer.Stop();
            }
        }

        public void SpawnBossTrap(int laneIndex, DishType dish, DefectCategory defect, DefectClass defectClass, bool isBomb)
        {
            EnsureInitialized();
            int clampedLane = Mathf.Clamp(laneIndex, 0, m_ActiveLaneCount - 1);
            PlateController plate = plateSpawner.SpawnBossTrap(clampedLane, dish, defect, defectClass, isBomb);
            UpdatePlateTransformAndFog(plate);
        }

        public void SetBossLaneSurge(int laneIndex, float secondsPerPlate, float duration)
        {
            EnsureInitialized();
            if (laneIndex < 0)
            {
                for (int i = 0; i < m_ActiveLaneCount; i++)
                {
                    ApplyLaneSurge(i, secondsPerPlate, duration);
                }
                return;
            }

            if (laneIndex < m_ActiveLaneCount)
            {
                ApplyLaneSurge(laneIndex, secondsPerPlate, duration);
            }
        }

        public void TriggerLaneReversal(int laneIndex, float warningSeconds)
        {
            EnsureInitialized();
            if (laneIndex < 0 || laneIndex >= m_ActiveLaneCount)
            {
                return;
            }

            ConveyorLane lane = lanes[laneIndex];
            if (lane == null)
            {
                return;
            }

            // Avoid double-triggering if boss event + direct call overlap within the same warning window.
            if (lane.IsWarningReversal)
            {
                return;
            }

            bool nextForward = lane.StartReversalWarning(warningSeconds);
            EventBus<LaneDirectionWarningEvent>.Raise(new LaneDirectionWarningEvent(laneIndex, nextForward, warningSeconds));

            if (warningSeconds <= 0f)
            {
                plateSpawner.SetLaneForward(laneIndex, nextForward);
            }
        }

        public Vector3 EvaluateLaneWorldPosition(int laneIndex, float normalizedProgress)
        {
            EnsureInitialized();
            ConveyorLane lane = GetLane(laneIndex);
            return lane != null ? lane.EvaluateWorldPosition(normalizedProgress) : Vector3.zero;
        }

        public void ClearAllPlates()
        {
            EnsureInitialized();
            plateSpawner.ReleaseAllPlates();
        }

        public ConveyorLane GetLane(int laneIndex)
        {
            EnsureInitialized();
            return laneIndex >= 0 && laneIndex < lanes.Length ? lanes[laneIndex] : null;
        }

        public IReadOnlyList<PlateController> GetActivePlates()
        {
            EnsureInitialized();
            return plateSpawner.ActivePlates;
        }

        public float GetEffectiveSecondsPerPlate(int laneIndex)
        {
            EnsureInitialized();
            ConveyorLane lane = GetLane(laneIndex);
            return lane != null ? lane.GetEffectiveSecondsPerPlate() : Mathf.Max(0.25f, m_Config.BaseSecondsPerPlate);
        }

        public void ActivateBooster(BoosterType booster, float durationOverride = -1f)
        {
            EnsureInitialized();

            switch (booster)
            {
                case BoosterType.ReverseBelt:
                {
                    float duration = durationOverride > 0f ? durationOverride : ReverseBoosterDuration;
                    m_ReverseTimer.Reset(duration);
                    m_ReverseTimer.Start();
                    break;
                }
                case BoosterType.Freeze:
                {
                    float duration = durationOverride > 0f ? durationOverride : FreezeBoosterDuration;
                    m_FreezeTimer.Reset(duration);
                    m_FreezeTimer.Start();
                    SetAllPlatesFrozen(true);
                    break;
                }
                case BoosterType.Magnifier:
                {
                    float duration = durationOverride > 0f ? durationOverride : MagnifierBoosterDuration;
                    m_MagnifierTimer.Reset(duration);
                    m_MagnifierTimer.Start();
                    plateSpawner.SetMagnifierActive(true);
                    break;
                }
                case BoosterType.OtterChef:
                {
                    ApplyOtterChefClear();
                    break;
                }
            }
        }

        public int ApplyOtterChefClear()
        {
            EnsureInitialized();

            IReadOnlyList<PlateController> active = plateSpawner.ActivePlates;
            int cleared = 0;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                PlateController plate = active[i];
                if (plate == null || !plate.IsDefectOrHazard)
                {
                    continue;
                }

                PlateOutcome outcome = plate.IsBomb ? PlateOutcome.TrashedBomb : PlateOutcome.TrashedDefect;
                EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                    outcome,
                    plate.DishType,
                    plate.StarTier,
                    plate.DefectCategory,
                    plate.DefectClass,
                    goldDelta: 0,
                    hygieneDelta: 0,
                    laneIndex: plate.LaneIndex,
                    isAccurateDecision: true,
                    breaksCombo: false,
                    usedCrossoverOrShift: plate.UsedCrossoverOrShift,
                    isBossSpawned: plate.IsBossSpawned));

                plateSpawner.ReleasePlate(plate);
                cleared++;
            }

            return cleared;
        }

        public void StepSimulation(float deltaTime)
        {
            EnsureInitialized();

            if (!m_HasConfig || m_IsPhasePaused || deltaTime <= 0f)
            {
                return;
            }

            TickBoosterTimers(deltaTime);

            if (IsFrozen)
            {
                return;
            }

            TickVariableSpeedCycle(deltaTime);
            TickAutoReversal(deltaTime);
            TickStutter(deltaTime);

            for (int i = 0; i < m_ActiveLaneCount; i++)
            {
                ConveyorLane lane = lanes[i];
                if (lane == null)
                {
                    continue;
                }

                lane.TickTimers(deltaTime, out bool directionFlipped, out bool surgeEnded);
                if (directionFlipped)
                {
                    plateSpawner.SetLaneForward(i, lane.IsForward);
                }

                if (directionFlipped || surgeEnded)
                {
                    plateSpawner.SetLaneSpawnInterval(i, lane.GetEffectiveSecondsPerPlate());
                }
            }

            plateSpawner.StepTimers(deltaTime, m_IsPhasePaused, IsFrozen, IsReversed);
            TickActiveBombs(deltaTime);
            AdvancePlates(deltaTime);
        }

        private void TickActiveBombs(float deltaTime)
        {
            IReadOnlyList<PlateController> plates = plateSpawner.ActivePlates;
            for (int i = plates.Count - 1; i >= 0; i--)
            {
                PlateController plate = plates[i];
                if (plate == null)
                {
                    continue;
                }

                plate.ExternalBombTick = true;
                plate.TickBomb(deltaTime);
            }
        }

        public bool TryApplyLaneTransfer(PlateController plate, float prevProgress, float nextProgress)
        {
            if (plate == null || plate.UsedCrossoverOrShift || m_ActiveLaneCount <= 1)
            {
                return false;
            }

            bool hasShift = m_Config.HasLaneShift || m_Config.PrimaryPattern == LanePattern.LaneShift;
            bool hasCrossover = m_Config.HasCrossover || m_Config.PrimaryPattern == LanePattern.Crossover;
            if (!hasShift && !hasCrossover)
            {
                return false;
            }

            bool crossedMidpoint =
                (prevProgress < TransferProgressPoint && nextProgress >= TransferProgressPoint) ||
                (prevProgress > TransferProgressPoint && nextProgress <= TransferProgressPoint);

            if (!crossedMidpoint)
            {
                return false;
            }

            int targetLane = plate.LaneIndex;
            if (hasCrossover)
            {
                if (plate.LaneIndex == 0)
                {
                    targetLane = 1;
                }
                else if (plate.LaneIndex == 1)
                {
                    targetLane = 0;
                }
            }
            else if (hasShift && plate.LaneIndex < m_ActiveLaneCount - 1)
            {
                targetLane = plate.LaneIndex + 1;
            }

            if (targetLane == plate.LaneIndex || targetLane < 0 || targetLane >= m_ActiveLaneCount)
            {
                return false;
            }

            plate.LaneIndex = targetLane;
            plate.UsedCrossoverOrShift = true;
            return true;
        }

        private void AdvancePlates(float deltaTime)
        {
            IReadOnlyList<PlateController> plates = plateSpawner.ActivePlates;
            float transitMult = Mathf.Max(1f, beltTransitMultiplier);

            for (int i = plates.Count - 1; i >= 0; i--)
            {
                PlateController plate = plates[i];
                if (plate == null)
                {
                    continue;
                }

                if (plate.IsBeingDragged)
                {
                    continue;
                }

                ConveyorLane lane = GetLane(plate.LaneIndex);
                if (lane == null)
                {
                    continue;
                }

                if (!m_IsStutterPaused)
                {
                    bool effectiveForward = IsReversed ? !lane.IsForward : lane.IsForward;
                    float transitDuration = Mathf.Max(0.5f, lane.GetEffectiveSecondsPerPlate() * transitMult);
                    float prevProgress = plate.NormalizedProgress;
                    float delta = (deltaTime / transitDuration) * (effectiveForward ? 1f : -1f);
                    float nextProgress = prevProgress + delta;

                    if (IsReversed)
                    {
                        plate.NormalizedProgress = Mathf.Clamp01(nextProgress);
                    }
                    else
                    {
                        TryApplyLaneTransfer(plate, prevProgress, nextProgress);
                        plate.NormalizedProgress = nextProgress;

                        bool expired = (effectiveForward && nextProgress >= 1f) || (!effectiveForward && nextProgress <= 0f);
                        if (expired)
                        {
                            HandlePlateExpiredOffBelt(plate);
                            continue;
                        }
                    }
                }

                UpdatePlateTransformAndFog(plate);
            }
        }

        private void HandlePlateExpiredOffBelt(PlateController plate)
        {
            bool wasDefect = plate.IsDefectOrHazard;
            bool isKeepOnlyLevel = m_Config.TargetOrders <= 0 && m_Config.LevelNumber < 5;

            if (!wasDefect && isKeepOnlyLevel)
            {
                // Levels 1-4 ("KEEP good plates"): clean plates reaching the end of the belt score Gold & GoodPlatesServed.
                EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                    PlateOutcome.ServedCorrect,
                    plate.DishType,
                    plate.StarTier,
                    DefectCategory.None,
                    DefectClass.None,
                    goldDelta: 100,
                    hygieneDelta: 5,
                    laneIndex: plate.LaneIndex,
                    isAccurateDecision: true,
                    breaksCombo: false,
                    usedCrossoverOrShift: plate.UsedCrossoverOrShift,
                    isBossSpawned: plate.IsBossSpawned));
                plateSpawner.ReleasePlate(plate);
                return;
            }

            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                PlateOutcome.ExpiredOffBelt,
                plate.DishType,
                plate.StarTier,
                plate.DefectCategory,
                plate.DefectClass,
                goldDelta: 0,
                hygieneDelta: wasDefect ? -25 : 0,
                laneIndex: plate.LaneIndex,
                isAccurateDecision: !wasDefect,
                breaksCombo: wasDefect,
                usedCrossoverOrShift: plate.UsedCrossoverOrShift,
                isBossSpawned: plate.IsBossSpawned));

            plateSpawner.ReleasePlate(plate);
        }

        private void UpdatePlateTransformAndFog(PlateController plate)
        {
            if (plate == null)
            {
                return;
            }

            ConveyorLane lane = GetLane(plate.LaneIndex);
            if (lane == null)
            {
                return;
            }

            plate.transform.position = lane.EvaluateWorldPosition(plate.NormalizedProgress);
            plate.SetInFog(lane.IsInFogZone(plate.NormalizedProgress));
        }

        private void TickBoosterTimers(float deltaTime)
        {
            if (m_FreezeTimer.IsRunning)
            {
                m_FreezeTimer.Tick(deltaTime);
                if (m_FreezeTimer.IsFinished)
                {
                    SetAllPlatesFrozen(false);
                }
            }

            if (m_ReverseTimer.IsRunning)
            {
                m_ReverseTimer.Tick(deltaTime);
            }

            if (m_MagnifierTimer.IsRunning)
            {
                m_MagnifierTimer.Tick(deltaTime);
                if (m_MagnifierTimer.IsFinished)
                {
                    plateSpawner.SetMagnifierActive(false);
                }
            }
        }

        private void TickVariableSpeedCycle(float deltaTime)
        {
            if (!m_Config.HasVariableSpeed || m_Config.SpeedCycleSeconds == null || m_Config.SpeedCycleSeconds.Length == 0)
            {
                return;
            }

            if (!m_SpeedCycleTimer.IsRunning)
            {
                return;
            }

            m_SpeedCycleTimer.Tick(deltaTime);
            if (m_SpeedCycleTimer.IsFinished)
            {
                int nextIdx = (m_SpeedCycleIndex + 1) % m_Config.SpeedCycleSeconds.Length;
                ApplySpeedCycleStep(nextIdx);
                float stepDur = m_Config.SpeedCycleStepDuration > 0f ? m_Config.SpeedCycleStepDuration : 8f;
                m_SpeedCycleTimer.Reset(stepDur);
                m_SpeedCycleTimer.Start();
            }
        }

        private void ApplySpeedCycleStep(int index)
        {
            if (m_Config.SpeedCycleSeconds == null || m_Config.SpeedCycleSeconds.Length == 0)
            {
                return;
            }

            m_SpeedCycleIndex = Mathf.Clamp(index, 0, m_Config.SpeedCycleSeconds.Length - 1);
            float cycleSpeed = Mathf.Max(0.25f, m_Config.SpeedCycleSeconds[m_SpeedCycleIndex]);

            for (int i = 0; i < m_ActiveLaneCount; i++)
            {
                ConveyorLane lane = lanes[i];
                if (lane == null)
                {
                    continue;
                }

                lane.SetBaseSecondsPerPlate(GetAdjustedLaneSpeed(m_Config.LevelNumber, i, cycleSpeed));
                plateSpawner.SetLaneSpawnInterval(i, lane.GetEffectiveSecondsPerPlate());
            }
        }

        private static float GetAdjustedLaneSpeed(int levelNumber, int laneIndex, float baseSeconds)
        {
            // GDD Lv22 (Three Belts): Lane 0 = 1.7->1.4s, Lane 1 = 1.8->1.5s (+0.1s), Lane 2 = 1.6->1.3s (-0.1s)
            if (levelNumber == 22)
            {
                float offset = laneIndex switch
                {
                    1 => 0.1f,
                    2 => -0.1f,
                    _ => 0f
                };
                return Mathf.Max(0.25f, baseSeconds + offset);
            }

            return Mathf.Max(0.25f, baseSeconds);
        }

        private bool ComputeStressCondition()
        {
            if (!m_HasConfig || m_IsPhasePaused)
            {
                return false;
            }

            if (m_Config.HasFog || m_Config.PrimaryPattern == LanePattern.Fog)
            {
                return true;
            }

            for (int i = 0; i < m_ActiveLaneCount; i++)
            {
                if (lanes[i] != null && lanes[i].GetEffectiveSecondsPerPlate() <= 1.21f)
                {
                    return true;
                }
            }

            if (plateSpawner != null)
            {
                IReadOnlyList<PlateController> active = plateSpawner.ActivePlates;
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i] != null && active[i].IsBomb)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void TickAutoReversal(float deltaTime)
        {
            if (m_Config.AutoReverseIntervalSeconds <= 0f || m_ActiveLaneCount <= 0 || !m_AutoReverseTimer.IsRunning)
            {
                return;
            }

            m_AutoReverseTimer.Tick(deltaTime);
            if (m_AutoReverseTimer.IsFinished)
            {
                int targetLane = m_NextAutoReverseLane % m_ActiveLaneCount;
                m_NextAutoReverseLane = (m_NextAutoReverseLane + 1) % m_ActiveLaneCount;
                TriggerLaneReversal(targetLane, 1f);

                m_AutoReverseTimer.Reset(m_Config.AutoReverseIntervalSeconds);
                m_AutoReverseTimer.Start();
            }
        }

        private void TickStutter(float deltaTime)
        {
            bool hasStutter = m_Config.HasStutter || m_Config.PrimaryPattern == LanePattern.Stutter;
            if (!hasStutter)
            {
                m_IsStutterPaused = false;
                return;
            }

            const float cycleDuration = StutterMoveSeconds + StutterPauseSeconds;
            m_StutterTimerElapsed = (m_StutterTimerElapsed + deltaTime) % cycleDuration;
            m_IsStutterPaused = m_StutterTimerElapsed >= StutterMoveSeconds;
        }

        private void ApplyLaneSurge(int laneIndex, float secondsPerPlate, float duration)
        {
            ConveyorLane lane = GetLane(laneIndex);
            if (lane == null)
            {
                return;
            }

            lane.StartSurge(secondsPerPlate, duration);
            plateSpawner.SetLaneSpawnInterval(laneIndex, lane.GetEffectiveSecondsPerPlate());
        }

        private void SetAllPlatesFrozen(bool frozen)
        {
            IReadOnlyList<PlateController> plates = plateSpawner.ActivePlates;
            for (int i = 0; i < plates.Count; i++)
            {
                if (plates[i] != null)
                {
                    plates[i].SetFrozen(frozen);
                }
            }
        }

        private void OnBoosterActivated(BoosterActivatedEvent evt)
        {
            ActivateBooster(evt.Booster, evt.DurationSeconds);
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            m_IsPhasePaused = evt.Current == LevelPhase.Paused
                || evt.Current == LevelPhase.IntroCutscene
                || evt.Current == LevelPhase.Result;
        }

        private void OnBossAction(BossActionEvent evt)
        {
            switch (evt.ActionType)
            {
                case BossActionType.MeiSpeedSurge:
                case BossActionType.RyuRandomLaneSurge:
                case BossActionType.VulpesSpeedBurst:
                    SetBossLaneSurge(evt.TargetLane, evt.SpeedSecondsPerPlate, evt.DurationSeconds);
                    break;
                case BossActionType.VulpesLaneReversal:
                    TriggerLaneReversal(evt.TargetLane, 1f);
                    break;
                case BossActionType.VulpesFinalChaos:
                    m_Config.HasCrossover = true;
                    break;
            }
        }

        private static bool GetConfigLaneForward(in LevelRuntimeConfig config, int index)
        {
            return index switch
            {
                0 => config.Lane0Forward,
                1 => config.Lane1Forward,
                2 => config.Lane2Forward,
                _ => true
            };
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;
            m_BoosterBinding = new EventBinding<BoosterActivatedEvent>(OnBoosterActivated);
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);
            m_BossBinding = new EventBinding<BossActionEvent>(OnBossAction);

            m_ReverseTimer = new CountdownTimer(ReverseBoosterDuration, false, false);
            m_FreezeTimer = new CountdownTimer(FreezeBoosterDuration, false, false);
            m_MagnifierTimer = new CountdownTimer(MagnifierBoosterDuration, false, false);
            m_SpeedCycleTimer = new CountdownTimer(8f, false, false);
            m_AutoReverseTimer = new CountdownTimer(0f, false, false);

            if (plateSpawner == null)
            {
                plateSpawner = GetComponent<PlateSpawner>();
                if (plateSpawner == null)
                {
                    plateSpawner = GetComponentInChildren<PlateSpawner>(true);
                }

                if (plateSpawner == null)
                {
                    plateSpawner = gameObject.AddComponent<PlateSpawner>();
                }
            }

            if (lanes == null || lanes.Length < PlateSpawner.MaxLanes)
            {
                lanes = new ConveyorLane[PlateSpawner.MaxLanes];
            }

            for (int i = 0; i < PlateSpawner.MaxLanes; i++)
            {
                if (lanes[i] == null)
                {
                    var laneGo = new GameObject($"ConveyorLane_{i}");
                    laneGo.transform.SetParent(transform, false);
                    lanes[i] = laneGo.AddComponent<ConveyorLane>();
                }
            }
        }
    }
}
