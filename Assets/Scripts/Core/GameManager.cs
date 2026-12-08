using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Data;
using UnityEngine;

namespace Ottershi.Core
{
    public class GameManager : PersistentSingleton<GameManager>, IGameController
    {
        [Header("Data Catalogs & Databases")]
        [SerializeField] private LevelDatabaseSO levelDatabase;
        [SerializeField] private SushiCatalogSO sushiCatalog;
        [SerializeField] private DefectCatalogSO defectCatalog;
        [SerializeField] private BoosterConfigSO boosterConfig;
        [SerializeField] private OttySkinConfigSO ottySkinConfig;

        [Header("Flow")]
        [SerializeField] private bool playIntroOnLevel1 = true;

        private LevelStateMachine m_StateMachine;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;
        private EventBinding<ComboChangedEvent> m_ComboChangedBinding;
        private bool m_Initialized;
        private bool m_IntroCompleted;
        private int m_CurrentLevelNumber;

        public LevelPhase CurrentPhase
        {
            get
            {
                EnsureInitialized();
                return m_StateMachine.CurrentPhase;
            }
        }

        public int CurrentLevelNumber => m_CurrentLevelNumber;

        public LevelDatabaseSO LevelDatabase
        {
            get
            {
                EnsureInitialized();
                return levelDatabase;
            }
        }

        public SushiCatalogSO SushiCatalog
        {
            get
            {
                EnsureInitialized();
                return sushiCatalog;
            }
        }

        public DefectCatalogSO DefectCatalog
        {
            get
            {
                EnsureInitialized();
                return defectCatalog;
            }
        }

        public BoosterConfigSO BoosterConfig
        {
            get
            {
                EnsureInitialized();
                return boosterConfig;
            }
        }

        public OttySkinConfigSO OttySkinConfig
        {
            get
            {
                EnsureInitialized();
                return ottySkinConfig;
            }
        }

        public bool PlayIntroOnLevel1
        {
            get => playIntroOnLevel1;
            set
            {
                playIntroOnLevel1 = value;
                if (value)
                {
                    m_IntroCompleted = false;
                }
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (Application.isPlaying && HasInstance && Instance != this)
            {
                return;
            }

            EnsureBindings();
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && HasInstance && Instance != this)
            {
                return;
            }

            EnsureBindings();
            EnsureInitialized();
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
            EventBus<ComboChangedEvent>.Register(m_ComboChangedBinding);
        }

        private void OnDisable()
        {
            if (m_LevelEndedBinding != null)
            {
                EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);
            }

            if (m_ComboChangedBinding != null)
            {
                EventBus<ComboChangedEvent>.Deregister(m_ComboChangedBinding);
            }
        }

        private void Update()
        {
            m_StateMachine?.Update(Time.deltaTime);
        }

        public void EnsureInitialized()
        {
            if (m_Initialized)
            {
                RegisterServices();
                return;
            }

            if (levelDatabase == null)
            {
                levelDatabase = LevelDatabaseSO.CreateRuntimeFallback();
            }

            if (sushiCatalog == null)
            {
                sushiCatalog = SushiCatalogSO.CreateRuntimeFallback();
            }

            if (defectCatalog == null)
            {
                defectCatalog = DefectCatalogSO.CreateRuntimeFallback();
            }

            if (boosterConfig == null)
            {
                boosterConfig = BoosterConfigSO.CreateRuntimeFallback();
            }

            if (ottySkinConfig == null)
            {
                ottySkinConfig = OttySkinConfigSO.CreateRuntimeFallback();
            }

            m_StateMachine ??= new LevelStateMachine();
            m_Initialized = true;
            RegisterServices();
        }

        public void ConfigureCatalogs(
            LevelDatabaseSO levels,
            SushiCatalogSO sushi,
            DefectCatalogSO defects = null,
            BoosterConfigSO boosters = null,
            OttySkinConfigSO skins = null)
        {
            if (levels != null) levelDatabase = levels;
            if (sushi != null) sushiCatalog = sushi;
            if (defects != null) defectCatalog = defects;
            if (boosters != null) boosterConfig = boosters;
            if (skins != null) ottySkinConfig = skins;
            m_Initialized = false;
            EnsureInitialized();
        }

        public LevelConfigSO GetCurrentLevelConfig()
        {
            EnsureInitialized();
            return levelDatabase.GetLevel(m_CurrentLevelNumber > 0 ? m_CurrentLevelNumber : 1);
        }

        public void StartLevel(int levelNumber)
        {
            StartLevel(levelNumber, skipIntro: false);
        }

        public void StartLevel(int levelNumber, bool skipIntro)
        {
            EnsureInitialized();

            int clamped = Mathf.Clamp(levelNumber, 1, levelDatabase.Count);
            m_CurrentLevelNumber = clamped;

            LevelConfigSO levelConfig = levelDatabase.GetLevel(clamped);
            LevelRuntimeConfig runtimeConfig = levelConfig.ToRuntimeConfig();

            if (ServiceLocator.Global.TryGet(out IConveyorController conveyor))
            {
                conveyor.ConfigureLevel(in runtimeConfig);
            }

            bool shouldShowIntro = !skipIntro && playIntroOnLevel1 && clamped == 1 && !m_IntroCompleted;
            LevelPhase initialPhase = shouldShowIntro ? LevelPhase.IntroCutscene : LevelPhase.Playing;
            m_StateMachine.SetPhase(initialPhase, clamped, forceReenter: true);

            EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent(
                runtimeConfig.LevelNumber,
                runtimeConfig.Boss,
                runtimeConfig.LaneCount,
                runtimeConfig.TargetOrders,
                runtimeConfig.TargetGold,
                runtimeConfig.RequiredAccuracyPercent));

            if (!shouldShowIntro && !string.IsNullOrEmpty(levelConfig.TutorialHint))
            {
                EventBus<TutorialHintEvent>.Raise(new TutorialHintEvent(levelConfig.LevelTitle, levelConfig.TutorialHint));
            }
        }

        public void PauseGame()
        {
            EnsureInitialized();
            LevelPhase current = m_StateMachine.CurrentPhase;
            if (current == LevelPhase.Playing || current == LevelPhase.Frenzy)
            {
                m_StateMachine.SetPhase(LevelPhase.Paused, m_CurrentLevelNumber);
            }
        }

        public void ResumeGame()
        {
            EnsureInitialized();
            if (m_StateMachine.CurrentPhase == LevelPhase.Paused)
            {
                LevelPhase target = m_StateMachine.LastActiveGameplayPhase == LevelPhase.Frenzy
                    ? LevelPhase.Frenzy
                    : LevelPhase.Playing;
                m_StateMachine.SetPhase(target, m_CurrentLevelNumber);
            }
        }

        public void CompleteIntroCutscene()
        {
            EnsureInitialized();
            m_IntroCompleted = true;

            if (m_StateMachine.CurrentPhase == LevelPhase.IntroCutscene)
            {
                m_StateMachine.SetPhase(LevelPhase.Playing, m_CurrentLevelNumber);
                LevelConfigSO levelConfig = levelDatabase.GetLevel(m_CurrentLevelNumber > 0 ? m_CurrentLevelNumber : 1);
                if (!string.IsNullOrEmpty(levelConfig.TutorialHint))
                {
                    EventBus<TutorialHintEvent>.Raise(new TutorialHintEvent(levelConfig.LevelTitle, levelConfig.TutorialHint));
                }
            }
        }

        public void ReturnToLevelSelect()
        {
            EnsureInitialized();
            if (ServiceLocator.Global.TryGet(out IConveyorController conveyor))
            {
                conveyor.ClearAllPlates();
            }

            m_StateMachine.SetPhase(LevelPhase.Result, m_CurrentLevelNumber);
            m_CurrentLevelNumber = 0;
        }

        private void EnsureBindings()
        {
            m_LevelEndedBinding ??= new EventBinding<LevelEndedEvent>(HandleLevelEnded);
            m_ComboChangedBinding ??= new EventBinding<ComboChangedEvent>(HandleComboChanged);
        }

        private void RegisterServices()
        {
            ServiceLocator global = ServiceLocator.Global;
            if (global == null)
            {
                return;
            }

            global.Register<IGameController>(this, overwrite: true);
            global.Register<IDishCatalog>(sushiCatalog, overwrite: true);
            global.Register(sushiCatalog, overwrite: true);
            global.Register(levelDatabase, overwrite: true);
            global.Register(defectCatalog, overwrite: true);
            global.Register(boosterConfig, overwrite: true);
            global.Register(ottySkinConfig, overwrite: true);
        }

        private void HandleLevelEnded(LevelEndedEvent evt)
        {
            if (m_StateMachine == null)
            {
                return;
            }

            m_StateMachine.SetPhase(LevelPhase.Result, m_CurrentLevelNumber);
        }

        private void HandleComboChanged(ComboChangedEvent evt)
        {
            if (m_StateMachine == null)
            {
                return;
            }

            LevelPhase current = m_StateMachine.CurrentPhase;
            if (evt.IsFrenzyActive && current == LevelPhase.Playing)
            {
                m_StateMachine.SetPhase(LevelPhase.Frenzy, m_CurrentLevelNumber);
            }
            else if (!evt.IsFrenzyActive && current == LevelPhase.Frenzy)
            {
                m_StateMachine.SetPhase(LevelPhase.Playing, m_CurrentLevelNumber);
            }
        }
    }
}
