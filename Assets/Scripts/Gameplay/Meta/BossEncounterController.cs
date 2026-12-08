using System;
using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Meta
{
    public readonly struct BossTickCommand
    {
        public readonly BossActionEvent Event;
        public readonly bool SpawnTrap;
        public readonly int TrapLane;
        public readonly DishType TrapDish;
        public readonly bool TriggerSurge;
        public readonly int SurgeLane;
        public readonly float SurgeSpeedSeconds;
        public readonly float SurgeDurationSeconds;
        public readonly bool TriggerReversal;
        public readonly int ReversalLane;
        public readonly float ReversalWarningSeconds;

        public BossTickCommand(
            BossActionEvent evt,
            bool spawnTrap = false,
            int trapLane = 0,
            DishType trapDish = DishType.SalmonNigiri,
            bool triggerSurge = false,
            int surgeLane = -1,
            float surgeSpeedSeconds = 1.2f,
            float surgeDurationSeconds = 4f,
            bool triggerReversal = false,
            int reversalLane = 0,
            float reversalWarningSeconds = 1f)
        {
            Event = evt;
            SpawnTrap = spawnTrap;
            TrapLane = trapLane;
            TrapDish = trapDish;
            TriggerSurge = triggerSurge;
            SurgeLane = surgeLane;
            SurgeSpeedSeconds = surgeSpeedSeconds;
            SurgeDurationSeconds = surgeDurationSeconds;
            TriggerReversal = triggerReversal;
            ReversalLane = reversalLane;
            ReversalWarningSeconds = reversalWarningSeconds;
        }
    }

    /// <summary>
    /// Pure C# Boss encounter state machine/scheduler for Lv17 (Mei), Lv25 (Ryu), Lv30 (Vulpes).
    /// </summary>
    public sealed class BossEncounterModel
    {
        public const float MeiTrapInterval = 8f;
        public const float MeiSurgeSpeed = 1.2f;
        public const float MeiSurgeDuration = 4f;

        public const float RyuSurgeInterval = 7f;
        public const float RyuSurgeSpeed = 0.9f;
        public const float RyuSurgeDuration = 4f;

        public const float VulpesBurstInterval = 7f;
        public const float VulpesBurstSpeed = 1.0f;
        public const float VulpesBurstDuration = 3f;
        public const float VulpesReversalInterval = 7f;
        public const float VulpesReversalWarning = 1f;
        public const float VulpesPhase2TimeSeconds = 35f;
        public const float VulpesPhase3TimeSeconds = 75f;

        private readonly System.Random m_Rng;

        public BossId ActiveBoss { get; private set; }
        public int LaneCount { get; private set; } = 1;
        public int TargetOrders { get; private set; }
        public int CompletedOrders { get; private set; }
        public int CurrentPhase { get; private set; }
        public float ElapsedSeconds { get; private set; }

        private float m_PrimaryTimer;
        private float m_SecondaryTimer;

        public BossEncounterModel(int seed = 4242)
        {
            m_Rng = new System.Random(seed);
        }

        public void Configure(BossId boss, int laneCount, int targetOrders)
        {
            ActiveBoss = boss;
            LaneCount = Math.Max(1, laneCount);
            TargetOrders = Math.Max(0, targetOrders);
            CompletedOrders = 0;
            ElapsedSeconds = 0f;
            CurrentPhase = boss == BossId.None ? 0 : 1;
            m_PrimaryTimer = 2.5f;
            m_SecondaryTimer = 4f;
        }

        public void SetOrderProgress(int completedOrders, List<BossTickCommand> outCommands)
        {
            CompletedOrders = Math.Max(0, completedOrders);
            if (ActiveBoss == BossId.Vulpes)
            {
                EvaluateVulpesPhaseTransition(outCommands);
            }
        }

        public void Tick(float deltaTime, List<BossTickCommand> outCommands)
        {
            outCommands.Clear();
            if (ActiveBoss == BossId.None || deltaTime <= 0f)
            {
                return;
            }

            ElapsedSeconds += deltaTime;

            switch (ActiveBoss)
            {
                case BossId.Mei:
                    TickMei(deltaTime, outCommands);
                    break;
                case BossId.Ryu:
                    TickRyu(deltaTime, outCommands);
                    break;
                case BossId.Vulpes:
                    TickVulpes(deltaTime, outCommands);
                    break;
            }
        }

        private void TickMei(float deltaTime, List<BossTickCommand> outCommands)
        {
            m_PrimaryTimer -= deltaTime;
            if (m_PrimaryTimer > 0f)
            {
                return;
            }

            m_PrimaryTimer = MeiTrapInterval;
            int lane = m_Rng.Next(0, LaneCount);
            DishType dish = (DishType)m_Rng.Next(0, (int)DishType.IkuraGunkan + 1);

            outCommands.Add(new BossTickCommand(
                new BossActionEvent(BossId.Mei, BossActionType.MeiThrowTrap, 1, lane, MeiSurgeSpeed, MeiSurgeDuration),
                spawnTrap: true,
                trapLane: lane,
                trapDish: dish));

            outCommands.Add(new BossTickCommand(
                new BossActionEvent(BossId.Mei, BossActionType.MeiSpeedSurge, 1, -1, MeiSurgeSpeed, MeiSurgeDuration),
                triggerSurge: true,
                surgeLane: -1,
                surgeSpeedSeconds: MeiSurgeSpeed,
                surgeDurationSeconds: MeiSurgeDuration));
        }

        private void TickRyu(float deltaTime, List<BossTickCommand> outCommands)
        {
            m_PrimaryTimer -= deltaTime;
            if (m_PrimaryTimer > 0f)
            {
                return;
            }

            m_PrimaryTimer = RyuSurgeInterval;
            int lane = m_Rng.Next(0, LaneCount);

            outCommands.Add(new BossTickCommand(
                new BossActionEvent(BossId.Ryu, BossActionType.RyuRandomLaneSurge, 1, lane, RyuSurgeSpeed, RyuSurgeDuration),
                triggerSurge: true,
                surgeLane: lane,
                surgeSpeedSeconds: RyuSurgeSpeed,
                surgeDurationSeconds: RyuSurgeDuration));
        }

        private void TickVulpes(float deltaTime, List<BossTickCommand> outCommands)
        {
            EvaluateVulpesPhaseTransition(outCommands);

            if (CurrentPhase == 1)
            {
                m_PrimaryTimer -= deltaTime;
                if (m_PrimaryTimer <= 0f)
                {
                    m_PrimaryTimer = VulpesBurstInterval;
                    int lane = m_Rng.Next(0, LaneCount);
                    outCommands.Add(new BossTickCommand(
                        new BossActionEvent(BossId.Vulpes, BossActionType.VulpesSpeedBurst, 1, lane, VulpesBurstSpeed, VulpesBurstDuration),
                        triggerSurge: true,
                        surgeLane: -1,
                        surgeSpeedSeconds: VulpesBurstSpeed,
                        surgeDurationSeconds: VulpesBurstDuration));
                }
            }
            else if (CurrentPhase == 2)
            {
                m_SecondaryTimer -= deltaTime;
                if (m_SecondaryTimer <= 0f)
                {
                    m_SecondaryTimer = VulpesReversalInterval;
                    int lane = m_Rng.Next(0, LaneCount);
                    outCommands.Add(new BossTickCommand(
                        new BossActionEvent(BossId.Vulpes, BossActionType.VulpesLaneReversal, 2, lane, 1.3f, VulpesReversalWarning),
                        triggerReversal: true,
                        reversalLane: lane,
                        reversalWarningSeconds: VulpesReversalWarning));
                }
            }
            else
            {
                m_PrimaryTimer -= deltaTime;
                if (m_PrimaryTimer <= 0f)
                {
                    m_PrimaryTimer = VulpesBurstInterval;
                    int trapLane = m_Rng.Next(0, LaneCount);
                    DishType dish = (DishType)m_Rng.Next(0, (int)DishType.IkuraGunkan + 1);
                    outCommands.Add(new BossTickCommand(
                        new BossActionEvent(BossId.Vulpes, BossActionType.VulpesSpeedBurst, 3, trapLane, VulpesBurstSpeed, VulpesBurstDuration),
                        spawnTrap: true,
                        trapLane: trapLane,
                        trapDish: dish,
                        triggerSurge: true,
                        surgeLane: -1,
                        surgeSpeedSeconds: VulpesBurstSpeed,
                        surgeDurationSeconds: VulpesBurstDuration));
                }

                m_SecondaryTimer -= deltaTime;
                if (m_SecondaryTimer <= 0f)
                {
                    m_SecondaryTimer = VulpesReversalInterval;
                    int lane = m_Rng.Next(0, LaneCount);
                    outCommands.Add(new BossTickCommand(
                        new BossActionEvent(BossId.Vulpes, BossActionType.VulpesLaneReversal, 3, lane, VulpesBurstSpeed, VulpesReversalWarning),
                        triggerReversal: true,
                        reversalLane: lane,
                        reversalWarningSeconds: VulpesReversalWarning));
                }
            }
        }

        private void EvaluateVulpesPhaseTransition(List<BossTickCommand> outCommands)
        {
            float orderProgress = TargetOrders > 0 ? CompletedOrders / (float)TargetOrders : 0f;
            int desiredPhase = 1;
            if (orderProgress >= 0.66f || ElapsedSeconds >= VulpesPhase3TimeSeconds)
            {
                desiredPhase = 3;
            }
            else if (orderProgress >= 0.33f || ElapsedSeconds >= VulpesPhase2TimeSeconds)
            {
                desiredPhase = 2;
            }

            if (desiredPhase <= CurrentPhase)
            {
                return;
            }

            CurrentPhase = desiredPhase;
            m_PrimaryTimer = 1.5f;
            m_SecondaryTimer = CurrentPhase == 2 ? VulpesReversalInterval : 3.5f;

            outCommands.Add(new BossTickCommand(
                new BossActionEvent(
                    BossId.Vulpes,
                    BossActionType.VulpesPhaseChanged,
                    CurrentPhase,
                    -1,
                    CurrentPhase >= 3 ? VulpesBurstSpeed : 1.3f,
                    0f)));

            if (CurrentPhase == 3)
            {
                outCommands.Add(new BossTickCommand(
                    new BossActionEvent(BossId.Vulpes, BossActionType.VulpesFinalChaos, 3, -1, VulpesBurstSpeed, 0f)));
            }
        }
    }

    public sealed class BossEncounterController : MonoBehaviour
    {
        private readonly BossEncounterModel m_Model = new();
        private readonly List<BossTickCommand> m_CommandBuffer = new(8);

        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseChangedBinding;
        private EventBinding<OrderCompletedEvent> m_OrderCompletedBinding;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;

        private LevelPhase m_CurrentPhase = LevelPhase.Playing;
        private bool m_EncounterActive;
        private IConveyorController m_Conveyor;

        public BossEncounterModel Model => m_Model;
        public BossId ActiveBoss => m_Model.ActiveBoss;
        public int CurrentBossPhase => m_Model.CurrentPhase;

        private void Awake()
        {
            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(HandleLevelStarted);
            m_PhaseChangedBinding = new EventBinding<LevelPhaseChangedEvent>(HandlePhaseChanged);
            m_OrderCompletedBinding = new EventBinding<OrderCompletedEvent>(HandleOrderCompleted);
            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(_ => m_EncounterActive = false);
        }

        private void OnEnable()
        {
            ServiceLocator.Global.Register(this, overwrite: true);

            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseChangedBinding);
            EventBus<OrderCompletedEvent>.Register(m_OrderCompletedBinding);
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseChangedBinding);
            EventBus<OrderCompletedEvent>.Deregister(m_OrderCompletedBinding);
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);

            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<BossEncounterController>();
            }
        }

        private void Update()
        {
            if (!m_EncounterActive || m_Model.ActiveBoss == BossId.None)
            {
                return;
            }

            if (m_CurrentPhase != LevelPhase.Playing && m_CurrentPhase != LevelPhase.Frenzy)
            {
                return;
            }

            m_Model.Tick(Time.deltaTime, m_CommandBuffer);
            DispatchCommands();
        }

        private void HandleLevelStarted(LevelStartedEvent evt)
        {
            m_Model.Configure(evt.Boss, evt.LaneCount, evt.TargetOrders);
            m_EncounterActive = evt.Boss != BossId.None;
            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out IGameController game))
            {
                m_CurrentPhase = game.CurrentPhase;
            }
            else
            {
                m_CurrentPhase = LevelPhase.Playing;
            }
        }

        private void HandlePhaseChanged(LevelPhaseChangedEvent evt)
        {
            m_CurrentPhase = evt.Current;
            if (evt.Current == LevelPhase.Result)
            {
                m_EncounterActive = false;
            }
        }

        private void HandleOrderCompleted(OrderCompletedEvent evt)
        {
            if (!m_EncounterActive)
            {
                return;
            }

            m_CommandBuffer.Clear();
            m_Model.SetOrderProgress(evt.OrderIndex + 1, m_CommandBuffer);
            DispatchCommands();
        }

        private void DispatchCommands()
        {
            if (m_CommandBuffer.Count == 0)
            {
                return;
            }

            IConveyorController conveyor = ResolveConveyor();
            for (int i = 0; i < m_CommandBuffer.Count; i++)
            {
                BossTickCommand cmd = m_CommandBuffer[i];
                if (conveyor != null)
                {
                    if (cmd.SpawnTrap)
                    {
                        bool isVulpesBomb = m_Model.ActiveBoss == BossId.Vulpes && m_Model.CurrentPhase >= 3 && (cmd.TrapLane & 1) == 0;
                        DefectCategory trapCat = m_Model.ActiveBoss == BossId.Mei
                            ? DefectCategory.C
                            : (isVulpesBomb ? DefectCategory.E : DefectCategory.D);
                        DefectClass trapCls = m_Model.ActiveBoss == BossId.Mei ? DefectClass.C2 : DefectClass.C3;
                        conveyor.SpawnBossTrap(cmd.TrapLane, cmd.TrapDish, trapCat, trapCls, isBomb: isVulpesBomb);
                    }

                    if (cmd.TriggerSurge)
                    {
                        if (cmd.SurgeLane < 0)
                        {
                            for (int lane = 0; lane < m_Model.LaneCount; lane++)
                            {
                                conveyor.SetBossLaneSurge(lane, cmd.SurgeSpeedSeconds, cmd.SurgeDurationSeconds);
                            }
                        }
                        else
                        {
                            conveyor.SetBossLaneSurge(cmd.SurgeLane, cmd.SurgeSpeedSeconds, cmd.SurgeDurationSeconds);
                        }
                    }

                    if (cmd.TriggerReversal)
                    {
                        conveyor.TriggerLaneReversal(cmd.ReversalLane, cmd.ReversalWarningSeconds);
                    }
                }

                EventBus<BossActionEvent>.Raise(cmd.Event);
            }

            m_CommandBuffer.Clear();
        }

        private IConveyorController ResolveConveyor()
        {
            if (m_Conveyor == null && ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.TryGet(out m_Conveyor);
            }

            return m_Conveyor;
        }
    }
}
