using He.Core.Attributes;
using He.Core.Audio;
using He.Core.Events;
using He.Core.Extensions;
using He.Core.Patterns;
using He.Core.Pooling;
using He.Core.SaveLoad;
using He.Core.StateMachines;
using He.Core.Timers;
using UnityEngine;

namespace He.Core.Samples
{
    /// <summary>
    /// Drop onto an empty GameObject in any scene to test all He Core Framework modules end-to-end.
    /// </summary>
    public class QuickStartBootstrap : MonoBehaviour
    {
        [Header("References")]
        [Required("Assign a projectile prefab to test PrefabPoolManager.")]
        [SerializeField] private QuickStartPooledProjectile projectilePrefab;
        [SerializeField] private SoundDataSO scoreSfx;

        [Header("Tuning & Inspector Attributes")]
        [MinMaxSlider(1f, 20f)]
        [SerializeField] private Vector2 bonusScoreRange = new(5f, 15f);

        [ReadOnly]
        [SerializeField] private int currentScore;

        [ReadOnly]
        [SerializeField] private string currentStateName;

        private EventBinding<PlayerScoredEvent> m_ScoreBinding;
        private StateMachine m_StateMachine;
        private TriggerPredicate m_ActivateTrigger;
        private CountdownTimer m_BoostTimer;
        private SaveLoadManager m_SaveManager;
        private QuickStartSaveProfile m_Profile;

        private void Awake()
        {
            // 1. Register plain C# SaveLoadManager into Global ServiceLocator
            m_SaveManager = new SaveLoadManager(new FileDataService(subFolder: "QuickStartSaves"));
            m_Profile = new QuickStartSaveProfile();
            m_SaveManager.Register(m_Profile);
            ServiceLocator.Global.Register(m_SaveManager, overwrite: true);

            // 2. Setup Zero-GC StateMachine + CountdownTimer
            m_StateMachine = new StateMachine();
            m_ActivateTrigger = new TriggerPredicate();
            m_BoostTimer = new CountdownTimer(3f);

            var idleState = new SimpleLogState("Idle");
            var boostState = new SimpleLogState("Boosted");

            m_StateMachine.AddTransition(idleState, boostState, m_ActivateTrigger);
            m_StateMachine.AddTransition(boostState, idleState, () => m_BoostTimer.IsFinished);
            m_StateMachine.OnStateChanged += (_, next) => currentStateName = next.ToString();
            m_StateMachine.SetState(idleState);

            // 3. Cache EventBinding once (Zero-GC)
            m_ScoreBinding = new EventBinding<PlayerScoredEvent>(HandlePlayerScored);
        }

        private void OnEnable()
        {
            EventBus<PlayerScoredEvent>.Register(m_ScoreBinding);
        }

        private void OnDisable()
        {
            EventBus<PlayerScoredEvent>.Deregister(m_ScoreBinding);
        }

        private void Update()
        {
            m_StateMachine.Update(Time.deltaTime);
        }

        private void OnDestroy()
        {
            m_BoostTimer?.Dispose();
        }

        private void HandlePlayerScored(PlayerScoredEvent evt)
        {
            Debug.Log($"[QuickStart] Scored +{evt.Delta} (Total: {evt.TotalScore})");
            if (scoreSfx != null)
            {
                AudioManager.Instance.PlaySound(scoreSfx, transform.position);
            }
        }

        [InspectorButton("Add Random Score + Trigger Boost", playModeOnly: true)]
        private void TriggerScoreAndBoost()
        {
            int delta = Mathf.RoundToInt(Random.Range(bonusScoreRange.x, bonusScoreRange.y));
            currentScore += delta;
            m_Profile.HighScore = Mathf.Max(m_Profile.HighScore, currentScore);

            m_BoostTimer.Start();
            m_ActivateTrigger.Trigger();

            EventBus<PlayerScoredEvent>.Raise(new PlayerScoredEvent(delta, currentScore));

            if (projectilePrefab.OrNull() != null)
            {
                PrefabPoolManager.Instance.Spawn(projectilePrefab, transform.position.Add(y: 1f), transform.rotation);
            }
        }

        [InspectorButton("Save Profile Slot", playModeOnly: true)]
        private void SaveDemoSlot()
        {
            ServiceLocator.Global.Get<SaveLoadManager>().SaveSlot("slot_01");
            Debug.Log($"[QuickStart] Saved HighScore={m_Profile.HighScore} to slot_01.");
        }

        [InspectorButton("Load Profile Slot", playModeOnly: true)]
        private void LoadDemoSlot()
        {
            bool loaded = ServiceLocator.Global.Get<SaveLoadManager>().LoadSlot("slot_01");
            if (loaded)
            {
                currentScore = m_Profile.HighScore;
                Debug.Log($"[QuickStart] Loaded HighScore={m_Profile.HighScore} from slot_01.");
            }
        }

        private sealed class SimpleLogState : BaseState
        {
            private readonly string m_Name;
            public SimpleLogState(string name) => m_Name = name;
            public override void OnEnter() => Debug.Log($"[QuickStart FSM] Entered {m_Name}");
            public override string ToString() => m_Name;
        }
    }
}
