using He.Core.Audio;
using He.Core.Events;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.UI
{
    /// <summary>
    /// Bridges Ottershi gameplay EventBus events to <see cref="AudioManager.PlaySound"/> safely
    /// whenever optional <see cref="SoundDataSO"/> assets are assigned.
    /// </summary>
    public sealed class AudioCueBridge : MonoBehaviour
    {
        [Header("Sound Cues (Optional)")]
        [SerializeField] private SoundDataSO serveGoodSound;
        [SerializeField] private SoundDataSO trashGoodSound;
        [SerializeField] private SoundDataSO mistakeSound;
        [SerializeField] private SoundDataSO orderCompletedSound;
        [SerializeField] private SoundDataSO comboMilestoneSound;
        [SerializeField] private SoundDataSO bombExplodedSound;
        [SerializeField] private SoundDataSO boosterActivatedSound;
        [SerializeField] private SoundDataSO bossActionSound;
        [SerializeField] private SoundDataSO levelWinSound;
        [SerializeField] private SoundDataSO levelLoseSound;

        private EventBinding<PlateEvaluatedEvent> m_PlateBinding;
        private EventBinding<OrderCompletedEvent> m_OrderBinding;
        private EventBinding<ComboChangedEvent> m_ComboBinding;
        private EventBinding<BombExplodedEvent> m_BombBinding;
        private EventBinding<BoosterActivatedEvent> m_BoosterBinding;
        private EventBinding<BossActionEvent> m_BossBinding;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;

        private void Awake()
        {
            m_PlateBinding = new EventBinding<PlateEvaluatedEvent>(OnPlateEvaluated);
            m_OrderBinding = new EventBinding<OrderCompletedEvent>(OnOrderCompleted);
            m_ComboBinding = new EventBinding<ComboChangedEvent>(OnComboChanged);
            m_BombBinding = new EventBinding<BombExplodedEvent>(OnBombExploded);
            m_BoosterBinding = new EventBinding<BoosterActivatedEvent>(OnBoosterActivated);
            m_BossBinding = new EventBinding<BossActionEvent>(OnBossAction);
            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(OnLevelEnded);
        }

        private void OnEnable()
        {
            EventBus<PlateEvaluatedEvent>.Register(m_PlateBinding);
            EventBus<OrderCompletedEvent>.Register(m_OrderBinding);
            EventBus<ComboChangedEvent>.Register(m_ComboBinding);
            EventBus<BombExplodedEvent>.Register(m_BombBinding);
            EventBus<BoosterActivatedEvent>.Register(m_BoosterBinding);
            EventBus<BossActionEvent>.Register(m_BossBinding);
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
        }

        private void OnDisable()
        {
            EventBus<PlateEvaluatedEvent>.Deregister(m_PlateBinding);
            EventBus<OrderCompletedEvent>.Deregister(m_OrderBinding);
            EventBus<ComboChangedEvent>.Deregister(m_ComboBinding);
            EventBus<BombExplodedEvent>.Deregister(m_BombBinding);
            EventBus<BoosterActivatedEvent>.Deregister(m_BoosterBinding);
            EventBus<BossActionEvent>.Deregister(m_BossBinding);
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);
        }

        private void OnPlateEvaluated(PlateEvaluatedEvent evt)
        {
            switch (evt.Outcome)
            {
                case PlateOutcome.ServedCorrect:
                    PlaySafe(serveGoodSound);
                    break;
                case PlateOutcome.TrashedDefect:
                case PlateOutcome.TrashedBomb:
                    PlaySafe(trashGoodSound);
                    break;
                case PlateOutcome.ServedWrongOrder:
                case PlateOutcome.ServedDefect:
                case PlateOutcome.ServedHazard:
                case PlateOutcome.TrashedGoodPlate:
                case PlateOutcome.SwipeMiss:
                    PlaySafe(mistakeSound);
                    break;
            }
        }

        private void OnOrderCompleted(OrderCompletedEvent _) => PlaySafe(orderCompletedSound);

        private void OnComboChanged(ComboChangedEvent evt)
        {
            if (evt.MilestoneReached > 0 || evt.IsFrenzyActive)
            {
                PlaySafe(comboMilestoneSound);
            }
        }

        private void OnBombExploded(BombExplodedEvent _) => PlaySafe(bombExplodedSound);

        private void OnBoosterActivated(BoosterActivatedEvent _) => PlaySafe(boosterActivatedSound);

        private void OnBossAction(BossActionEvent _) => PlaySafe(bossActionSound);

        private void OnLevelEnded(LevelEndedEvent evt)
        {
            PlaySafe(evt.Passed ? levelWinSound : levelLoseSound);
        }

        private static void PlaySafe(SoundDataSO soundData)
        {
            if (soundData == null || AudioManager.Instance == null)
            {
                return;
            }

            AudioManager.Instance.PlaySound(soundData);
        }
    }
}
