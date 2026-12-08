using System;
using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.Timers;
using Ottershi.Core;
using Ottershi.Gameplay.Meta;
using Ottershi.Gameplay.Orders;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Kaiten-zushi Gameplay HUD styled with <see cref="ColorSushiPalette"/>.
    /// Zero-GC in Update: caches integer/percent display values and only assigns Text.text on change.
    /// </summary>
    public sealed class GameplayHudView : MonoBehaviour
    {
        [Serializable]
        public struct OrderSlotWidgets
        {
            public GameObject root;
            public Image dishIcon;
            public Text dishNameText;
            public Text starText;
            public Image fulfilledBadge;
        }

        [Serializable]
        public struct MergeSlotWidgets
        {
            public GameObject root;
            public Image background;
            public Image dishIcon;
            public Text starText;
            public Button discardButton;
        }

        [Serializable]
        public struct BoosterButtonWidgets
        {
            public BoosterType boosterType;
            public Button button;
            public Image cooldownFill;
            public Text stockText;
        }

        private static readonly string[] s_BoosterNames = { "LÚP", "ĐẢO", "BĂNG", "OTTY" };
        private static readonly string[] s_StarLabels = { "", "★", "★★", "★★★" };
        private static readonly string[] s_DishShortNames =
        {
            "Cá Hồi", "Cá Ngừ", "Tôm Ebi", "Lươn Nhật", "Trứng Cuộn",
            "Maki Bơ", "Cuộn Hồi", "Mè Cali", "Trứng Cua", "Trứng Hồi", "HOÀNG KIM"
        };

        [Header("Root & Layout Colors")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image headerBackground;
        [SerializeField] private Image counterSurface;
        [SerializeField] private Image conveyorBackdrop;

        [Header("Top Stats")]
        [SerializeField] private Image hygieneFillBar;
        [SerializeField] private Image hygieneHeartIcon;
        [SerializeField] private Text hygieneText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text crabCoinsText;
        [SerializeField] private Text ordersProgressText;
        [SerializeField] private Text levelBadgeText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Image soundIconImage;

        [Header("Combo & Frenzy")]
        [SerializeField] private GameObject comboBannerRoot;
        [SerializeField] private Image comboBannerBackground;
        [SerializeField] private Text comboText;
        [SerializeField] private GameObject frenzyTag;

        [Header("Order Board & Guest")]
        [SerializeField] private Image orderBoardTabletImage;
        [SerializeField] private Image guestPortraitImage;
        [SerializeField] private Sprite[] guestPortraits = new Sprite[9];
        [SerializeField] private OrderSlotWidgets[] orderSlots = new OrderSlotWidgets[3];

        [Header("Order Table Merge Slots")]
        [SerializeField] private MergeSlotWidgets[] mergeSlots = new MergeSlotWidgets[3];

        [Header("Trash Bin 4 States")]
        [SerializeField] private Image trashBinImage;
        [SerializeField] private Sprite binCloseSprite;
        [SerializeField] private Sprite binOpenSprite;
        [SerializeField] private Sprite binOpenHoverSprite;
        [SerializeField] private Sprite binFullSprite;

        [Header("4 Booster Buttons")]
        [SerializeField] private BoosterButtonWidgets[] boosterButtons = new BoosterButtonWidgets[4];

        [Header("Boss & Tutorial Banners")]
        [SerializeField] private GameObject bossBannerRoot;
        [SerializeField] private Image bossBannerBackground;
        [SerializeField] private Text bossBannerText;
        [SerializeField] private GameObject tutorialBannerRoot;
        [SerializeField] private Text tutorialBannerText;

        private IScoreHygieneProvider m_ScoreProvider;
        private IBoosterRuntime m_BoosterRuntime;
        private IDishCatalog m_DishCatalog;

        // Cached display values for zero-GC Update
        private int m_LastGold = int.MinValue;
        private int m_LastHygiene = int.MinValue;
        private int m_LastMaxHygiene = int.MinValue;
        private int m_LastAccuracyTenths = int.MinValue;
        private int m_LastCombo = int.MinValue;
        private bool m_LastFrenzy;
        private int m_LastCompletedOrders = int.MinValue;
        private int m_LastTargetOrders = int.MinValue;
        private int m_LastCrabCoins = int.MinValue;
        private int m_LastLevel = int.MinValue;
        private readonly int[] m_LastBoosterStocks = { int.MinValue, int.MinValue, int.MinValue, int.MinValue };
        private readonly float[] m_LastCooldownFills = { -1f, -1f, -1f, -1f };

        private int m_GuestIndex;
        private BinVisualState m_BinState = BinVisualState.Closed;
        private CountdownTimer m_BinPulseTimer;
        private CountdownTimer m_BossBannerTimer;
        private CountdownTimer m_TutorialTimer;

        private OrderBoardController m_OrderBoard;
        private OrderTableMergeController m_MergeTable;
        private ScoreHygieneTracker m_ScoreTracker;
        private bool m_DirectEventsWired;
        private bool m_IsMuted;

        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;
        private EventBinding<OrderCompletedEvent> m_OrderCompletedBinding;
        private EventBinding<ComboChangedEvent> m_ComboBinding;
        private EventBinding<HygieneChangedEvent> m_HygieneBinding;
        private EventBinding<CurrencyChangedEvent> m_CurrencyBinding;
        private EventBinding<BossActionEvent> m_BossBinding;
        private EventBinding<PlateEvaluatedEvent> m_PlateBinding;
        private EventBinding<BoosterActivatedEvent> m_BoosterBinding;
        private EventBinding<TutorialHintEvent> m_TutorialBinding;

        private void Awake()
        {
            m_BinPulseTimer = new CountdownTimer(0.45f, useUnscaledTime: false, autoRegister: false);
            m_BossBannerTimer = new CountdownTimer(3.0f, useUnscaledTime: false, autoRegister: false);
            m_TutorialTimer = new CountdownTimer(4.0f, useUnscaledTime: false, autoRegister: false);

            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnPhaseChanged);
            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(OnLevelStarted);
            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(OnLevelEnded);
            m_OrderCompletedBinding = new EventBinding<OrderCompletedEvent>(OnOrderCompleted);
            m_ComboBinding = new EventBinding<ComboChangedEvent>(OnComboChanged);
            m_HygieneBinding = new EventBinding<HygieneChangedEvent>(OnHygieneChanged);
            m_CurrencyBinding = new EventBinding<CurrencyChangedEvent>(OnCurrencyChanged);
            m_BossBinding = new EventBinding<BossActionEvent>(OnBossAction);
            m_PlateBinding = new EventBinding<PlateEvaluatedEvent>(OnPlateEvaluated);
            m_BoosterBinding = new EventBinding<BoosterActivatedEvent>(OnBoosterActivated);
            m_TutorialBinding = new EventBinding<TutorialHintEvent>(OnTutorialHint);

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(OnPauseClicked);
            }

            if (soundToggleButton != null)
            {
                soundToggleButton.onClick.AddListener(OnSoundToggleClicked);
            }

            WireBoosterButtons();
            WireMergeDiscardButtons();
            ApplyPalette();
        }

        private void OnEnable()
        {
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
            EventBus<OrderCompletedEvent>.Register(m_OrderCompletedBinding);
            EventBus<ComboChangedEvent>.Register(m_ComboBinding);
            EventBus<HygieneChangedEvent>.Register(m_HygieneBinding);
            EventBus<CurrencyChangedEvent>.Register(m_CurrencyBinding);
            EventBus<BossActionEvent>.Register(m_BossBinding);
            EventBus<PlateEvaluatedEvent>.Register(m_PlateBinding);
            EventBus<BoosterActivatedEvent>.Register(m_BoosterBinding);
            EventBus<TutorialHintEvent>.Register(m_TutorialBinding);

            ResolveServices();
            m_IsMuted = AudioListener.pause;
            RefreshSoundToggleVisual();
            SyncPhaseVisibility();
        }

        private void OnDisable()
        {
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);
            EventBus<OrderCompletedEvent>.Deregister(m_OrderCompletedBinding);
            EventBus<ComboChangedEvent>.Deregister(m_ComboBinding);
            EventBus<HygieneChangedEvent>.Deregister(m_HygieneBinding);
            EventBus<CurrencyChangedEvent>.Deregister(m_CurrencyBinding);
            EventBus<BossActionEvent>.Deregister(m_BossBinding);
            EventBus<PlateEvaluatedEvent>.Deregister(m_PlateBinding);
            EventBus<BoosterActivatedEvent>.Deregister(m_BoosterBinding);
            EventBus<TutorialHintEvent>.Deregister(m_TutorialBinding);
            UnwireDirectSceneEvents();
        }

        private void OnDestroy()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseClicked);
            }

            if (soundToggleButton != null)
            {
                soundToggleButton.onClick.RemoveListener(OnSoundToggleClicked);
            }

            if (boosterButtons != null)
            {
                for (int i = 0; i < boosterButtons.Length; i++)
                {
                    if (boosterButtons[i].button != null)
                    {
                        boosterButtons[i].button.onClick.RemoveAllListeners();
                    }
                }
            }

            if (mergeSlots != null)
            {
                for (int i = 0; i < mergeSlots.Length; i++)
                {
                    if (mergeSlots[i].discardButton != null)
                    {
                        mergeSlots[i].discardButton.onClick.RemoveAllListeners();
                    }
                }
            }

            m_BinPulseTimer?.Dispose();
            m_BossBannerTimer?.Dispose();
            m_TutorialTimer?.Dispose();
        }

        private void Update()
        {
            if (panelRoot != null && !panelRoot.activeSelf)
            {
                return;
            }

            ResolveServices();
            PollStatsZeroGc();
            PollBoostersZeroGc();
            TickTransientTimers();
        }

        public void SetTrashBinState(BinVisualState state)
        {
            m_BinState = state;
            if (trashBinImage == null)
            {
                return;
            }

            Sprite target = state switch
            {
                BinVisualState.Open => binOpenSprite,
                BinVisualState.OpenHover => binOpenHoverSprite != null ? binOpenHoverSprite : binOpenSprite,
                BinVisualState.Full => binFullSprite != null ? binFullSprite : binCloseSprite,
                _ => binCloseSprite
            };

            if (target != null)
            {
                trashBinImage.sprite = target;
            }
        }

        public void SetOrderSlot(int index, DishType dish, StarTier stars, bool fulfilled, bool active)
        {
            if (orderSlots == null || (uint)index >= (uint)orderSlots.Length)
            {
                return;
            }

            ref OrderSlotWidgets slot = ref orderSlots[index];
            if (slot.root != null)
            {
                slot.root.SetActive(active);
            }

            if (!active)
            {
                return;
            }

            if (m_DishCatalog == null)
            {
                ResolveServices();
            }

            if (slot.dishIcon != null && m_DishCatalog != null &&
                m_DishCatalog.TryGetDishVisuals(dish, out Sprite goodSprite, out _, out _))
            {
                if (goodSprite != null)
                {
                    slot.dishIcon.sprite = goodSprite;
                    slot.dishIcon.enabled = true;
                }

                slot.dishIcon.color = fulfilled ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }

            if (slot.dishNameText != null)
            {
                int idx = Mathf.Clamp((int)dish, 0, s_DishShortNames.Length - 1);
                slot.dishNameText.text = s_DishShortNames[idx];
            }

            if (slot.starText != null)
            {
                int starIdx = Mathf.Clamp((int)stars, 1, 3);
                slot.starText.text = s_StarLabels[starIdx];
            }

            if (slot.fulfilledBadge != null)
            {
                slot.fulfilledBadge.gameObject.SetActive(fulfilled);
            }
        }

        public void SetMergeSlot(int index, DishType dish, StarTier stars, bool occupied)
        {
            if (mergeSlots == null || (uint)index >= (uint)mergeSlots.Length)
            {
                return;
            }

            if (occupied && m_DishCatalog == null)
            {
                ResolveServices();
            }

            ref MergeSlotWidgets slot = ref mergeSlots[index];
            if (slot.background != null)
            {
                bool hasCustomCard = slot.background.sprite != null && slot.background.sprite.name != "SharedWhiteSprite";
                slot.background.color = hasCustomCard
                    ? (occupied ? new Color(1f, 0.92f, 0.74f, 1f) : Color.white)
                    : (occupied ? ColorSushiPalette.PalePeach : ColorSushiPalette.WarmTaupe);
            }

            if (slot.dishIcon != null)
            {
                if (occupied && m_DishCatalog != null &&
                    m_DishCatalog.TryGetDishVisuals(dish, out Sprite goodSprite, out _, out _))
                {
                    slot.dishIcon.sprite = goodSprite;
                    slot.dishIcon.enabled = true;
                }
                else
                {
                    slot.dishIcon.enabled = false;
                }
            }

            if (slot.starText != null)
            {
                int starIdx = occupied ? Mathf.Clamp((int)stars, 1, 3) : 0;
                slot.starText.text = s_StarLabels[starIdx];
            }
        }

        private void ApplyPalette()
        {
            if (headerBackground != null)
            {
                bool customHeader = headerBackground.sprite != null && headerBackground.sprite.name != "SharedWhiteSprite";
                headerBackground.color = customHeader ? Color.white : ColorSushiPalette.DarkTeal;
            }

            if (counterSurface != null)
            {
                bool customCounter = counterSurface.sprite != null && counterSurface.sprite.name != "SharedWhiteSprite";
                counterSurface.color = customCounter ? Color.white : ColorSushiPalette.WarmTaupe;
            }

            if (conveyorBackdrop != null) conveyorBackdrop.color = ColorSushiPalette.SlateGray;
            if (hygieneFillBar != null) hygieneFillBar.color = ColorSushiPalette.BrightTurquoise;

            if (comboBannerBackground != null)
            {
                bool customCombo = comboBannerBackground.sprite != null && comboBannerBackground.sprite.name != "SharedWhiteSprite";
                comboBannerBackground.color = customCombo ? Color.white : ColorSushiPalette.VibrantOrange;
            }

            if (bossBannerBackground != null)
            {
                bool customBoss = bossBannerBackground.sprite != null && bossBannerBackground.sprite.name != "SharedWhiteSprite";
                bossBannerBackground.color = customBoss ? new Color(1f, 0.85f, 0.80f, 1f) : ColorSushiPalette.DeepMaroon;
            }
        }

        public bool IsSoundMuted => m_IsMuted;

        private void OnSoundToggleClicked()
        {
            m_IsMuted = !m_IsMuted;
            AudioListener.pause = m_IsMuted;
            RefreshSoundToggleVisual();
        }

        private void RefreshSoundToggleVisual()
        {
            if (soundIconImage != null)
            {
                soundIconImage.color = m_IsMuted ? new Color(1f, 0.45f, 0.45f, 0.40f) : Color.white;
            }
        }

        private void WireBoosterButtons()
        {
            if (boosterButtons == null)
            {
                return;
            }

            for (int i = 0; i < boosterButtons.Length; i++)
            {
                BoosterButtonWidgets btn = boosterButtons[i];
                if (btn.button == null)
                {
                    continue;
                }

                BoosterType capturedType = btn.boosterType;
                btn.button.onClick.AddListener(() => OnBoosterClicked(capturedType));
            }
        }

        private void WireMergeDiscardButtons()
        {
            if (mergeSlots == null)
            {
                return;
            }

            for (int i = 0; i < mergeSlots.Length; i++)
            {
                Button btn = mergeSlots[i].discardButton;
                if (btn == null && mergeSlots[i].root != null)
                {
                    btn = mergeSlots[i].root.GetComponent<Button>();
                }

                if (btn == null)
                {
                    continue;
                }

                int slotIndex = i;
                btn.onClick.AddListener(() => OnMergeSlotDiscardClicked(slotIndex));
            }
        }

        private void OnMergeSlotDiscardClicked(int slotIndex)
        {
            EnsureOrderSourcesResolved();
            m_MergeTable?.DiscardSlotToTrash(slotIndex);
        }

        private void OnBoosterClicked(BoosterType type)
        {
            ResolveServices();
            m_BoosterRuntime?.TryActivate(type);
        }

        private static void OnPauseClicked()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.PauseGame();
            }
        }

        private void ResolveServices()
        {
            if (ServiceLocator.Global == null)
            {
                return;
            }

            if (m_ScoreProvider == null) ServiceLocator.Global.TryGet(out m_ScoreProvider);
            if (m_BoosterRuntime == null) ServiceLocator.Global.TryGet(out m_BoosterRuntime);
            if (m_DishCatalog == null) ServiceLocator.Global.TryGet(out m_DishCatalog);
            EnsureOrderSourcesResolved();
        }

        private void PollStatsZeroGc()
        {
            if (m_ScoreProvider == null)
            {
                return;
            }

            int gold = m_ScoreProvider.CurrentGold;
            if (gold != m_LastGold)
            {
                m_LastGold = gold;
                if (goldText != null) goldText.text = $"ĐIỂM: {gold}";
            }

            int hygiene = m_ScoreProvider.CurrentHygiene;
            int maxHygiene = Mathf.Max(1, m_ScoreProvider.MaxHygiene);
            if (hygiene != m_LastHygiene || maxHygiene != m_LastMaxHygiene)
            {
                m_LastHygiene = hygiene;
                m_LastMaxHygiene = maxHygiene;
                if (hygieneFillBar != null) hygieneFillBar.fillAmount = Mathf.Clamp01((float)hygiene / maxHygiene);
                if (hygieneText != null) hygieneText.text = $"VỆ SINH {hygiene}/{maxHygiene}";
            }

            int accTenths = Mathf.RoundToInt(m_ScoreProvider.CurrentAccuracyPercent * 10f);
            if (accTenths != m_LastAccuracyTenths)
            {
                m_LastAccuracyTenths = accTenths;
                if (accuracyText != null)
                {
                    int whole = accTenths / 10;
                    int frac = Mathf.Abs(accTenths % 10);
                    accuracyText.text = $"CHÍNH XÁC {whole}.{frac}%";
                }
            }

            int completed = m_ScoreProvider.CompletedOrders;
            int target = m_ScoreProvider.TargetOrders;
            if (completed != m_LastCompletedOrders || target != m_LastTargetOrders)
            {
                m_LastCompletedOrders = completed;
                m_LastTargetOrders = target;
                if (ordersProgressText != null)
                {
                    ordersProgressText.text = target > 0 ? $"ĐƠN HÀNG {completed}/{target}" : $"ĐƠN HÀNG {completed}";
                }
            }

            if (m_BoosterRuntime is BoosterShopAndRuntime shopRuntime)
            {
                int crab = shopRuntime.CrabCoins;
                if (crab != m_LastCrabCoins)
                {
                    m_LastCrabCoins = crab;
                    if (crabCoinsText != null) crabCoinsText.text = $"CUA: {crab}";
                }
            }

            int combo = m_ScoreProvider.CurrentCombo;
            if (combo != m_LastCombo)
            {
                m_LastCombo = combo;
                if (comboBannerRoot != null) comboBannerRoot.SetActive(combo >= 2);
                if (comboText != null) comboText.text = $"COMBO x{combo}";
            }
        }

        private void PollBoostersZeroGc()
        {
            if (m_BoosterRuntime == null || boosterButtons == null)
            {
                return;
            }

            int count = Mathf.Min(boosterButtons.Length, 4);
            for (int i = 0; i < count; i++)
            {
                BoosterButtonWidgets w = boosterButtons[i];
                int typeIdx = Mathf.Clamp((int)w.boosterType, 0, 3);
                int stock = m_BoosterRuntime.GetStock(w.boosterType);
                if (stock != m_LastBoosterStocks[typeIdx])
                {
                    m_LastBoosterStocks[typeIdx] = stock;
                    if (w.stockText != null)
                    {
                        w.stockText.text = $"{s_BoosterNames[typeIdx]} x{stock}";
                    }
                }

                float rem = m_BoosterRuntime.GetCooldownRemaining(w.boosterType);
                float dur = m_BoosterRuntime.GetCooldownDuration(w.boosterType);
                float fill = dur > 0.001f ? Mathf.Clamp01(rem / dur) : 0f;
                if (!Mathf.Approximately(fill, m_LastCooldownFills[typeIdx]))
                {
                    m_LastCooldownFills[typeIdx] = fill;
                    if (w.cooldownFill != null)
                    {
                        w.cooldownFill.fillAmount = fill;
                    }
                }

                if (w.button != null)
                {
                    bool canUse = stock > 0 && rem <= 0.001f;
                    if (w.button.interactable != canUse)
                    {
                        w.button.interactable = canUse;
                    }
                }
            }
        }

        private void TickTransientTimers()
        {
            if (m_BinPulseTimer.IsRunning)
            {
                m_BinPulseTimer.Tick(Time.deltaTime);
                if (m_BinPulseTimer.IsFinished)
                {
                    SetTrashBinState(m_LastHygiene <= m_LastMaxHygiene * 0.25f ? BinVisualState.Full : BinVisualState.Closed);
                }
            }

            if (m_BossBannerTimer.IsRunning)
            {
                m_BossBannerTimer.Tick(Time.deltaTime);
                if (m_BossBannerTimer.IsFinished && bossBannerRoot != null)
                {
                    bossBannerRoot.SetActive(false);
                }
            }

            if (m_TutorialTimer.IsRunning)
            {
                m_TutorialTimer.Tick(Time.deltaTime);
                if (m_TutorialTimer.IsFinished && tutorialBannerRoot != null)
                {
                    tutorialBannerRoot.SetActive(false);
                }
            }
        }

        private void OnPhaseChanged(LevelPhaseChangedEvent evt)
        {
            bool visible = evt.Current == LevelPhase.Playing || evt.Current == LevelPhase.Frenzy || evt.Current == LevelPhase.Paused;
            if (panelRoot != null && panelRoot.activeSelf != visible)
            {
                panelRoot.SetActive(visible);
            }

            bool frenzy = evt.Current == LevelPhase.Frenzy;
            if (frenzy != m_LastFrenzy)
            {
                m_LastFrenzy = frenzy;
                if (frenzyTag != null) frenzyTag.SetActive(frenzy);
            }
        }

        private void SyncPhaseVisibility()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                LevelPhase phase = game.CurrentPhase;
                bool visible = phase == LevelPhase.Playing || phase == LevelPhase.Frenzy || phase == LevelPhase.Paused;
                if (panelRoot != null) panelRoot.SetActive(visible);
                return;
            }

            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnLevelStarted(LevelStartedEvent evt)
        {
            if (evt.LevelNumber != m_LastLevel)
            {
                m_LastLevel = evt.LevelNumber;
                if (levelBadgeText != null) levelBadgeText.text = $"MÀN {evt.LevelNumber}";
            }

            CycleGuestPortrait();
            SetTrashBinState(BinVisualState.Closed);

            if (tutorialBannerRoot != null)
            {
                tutorialBannerRoot.SetActive(false);
            }
            m_TutorialTimer.Stop();

            if (evt.Boss != BossId.None)
            {
                ShowBossBanner($"CẢNH BÁO BOSS: {evt.Boss}!");
            }
            else if (bossBannerRoot != null)
            {
                bossBannerRoot.SetActive(false);
            }

            SyncOrderAndMergeSlotsFromScene();
        }

        private void OnLevelEnded(LevelEndedEvent _)
        {
            if (bossBannerRoot != null) bossBannerRoot.SetActive(false);
            if (tutorialBannerRoot != null) tutorialBannerRoot.SetActive(false);
        }

        private void OnOrderCompleted(OrderCompletedEvent _)
        {
            CycleGuestPortrait();
            SyncOrderAndMergeSlotsFromScene();
        }

        private void OnComboChanged(ComboChangedEvent evt)
        {
            if (evt.IsFrenzyActive != m_LastFrenzy)
            {
                m_LastFrenzy = evt.IsFrenzyActive;
                if (frenzyTag != null) frenzyTag.SetActive(evt.IsFrenzyActive);
            }

            if (evt.ComboCount != m_LastCombo)
            {
                m_LastCombo = evt.ComboCount;
                if (comboBannerRoot != null) comboBannerRoot.SetActive(evt.ComboCount >= 2);
                if (comboText != null) comboText.text = $"COMBO x{evt.ComboCount}";
            }
        }

        private void OnHygieneChanged(HygieneChangedEvent evt)
        {
            if (evt.CurrentHygiene <= evt.MaxHygiene * 0.25f && m_BinState == BinVisualState.Closed)
            {
                SetTrashBinState(BinVisualState.Full);
            }
        }

        private void OnCurrencyChanged(CurrencyChangedEvent evt)
        {
            if (evt.Gold != m_LastGold)
            {
                m_LastGold = evt.Gold;
                if (goldText != null) goldText.text = $"ĐIỂM: {evt.Gold}";
            }

            if (evt.CrabCoins != m_LastCrabCoins)
            {
                m_LastCrabCoins = evt.CrabCoins;
                if (crabCoinsText != null) crabCoinsText.text = $"CUA: {evt.CrabCoins}";
            }
        }

        private void OnBossAction(BossActionEvent evt)
        {
            ShowBossBanner($"BOSS {evt.Boss}: {evt.ActionType}");
        }

        private void OnPlateEvaluated(PlateEvaluatedEvent evt)
        {
            if (evt.Outcome == PlateOutcome.TrashedDefect || evt.Outcome == PlateOutcome.TrashedBomb)
            {
                SetTrashBinState(BinVisualState.Open);
                m_BinPulseTimer.Reset(0.45f);
                m_BinPulseTimer.Start();
            }

            SyncOrderAndMergeSlotsFromScene();
        }

        private void OnBoosterActivated(BoosterActivatedEvent _)
        {
            PollBoostersZeroGc();
        }

        private void OnTutorialHint(TutorialHintEvent evt)
        {
            if (tutorialBannerRoot != null) tutorialBannerRoot.SetActive(true);
            if (tutorialBannerText != null) tutorialBannerText.text = $"{evt.Title}: {evt.Message}";
            m_TutorialTimer.Reset(4.0f);
            m_TutorialTimer.Start();
        }

        private void ShowBossBanner(string text)
        {
            if (bossBannerRoot != null) bossBannerRoot.SetActive(true);
            if (bossBannerText != null) bossBannerText.text = text;
            m_BossBannerTimer.Reset(3.0f);
            m_BossBannerTimer.Start();
        }

        private void CycleGuestPortrait()
        {
            if (guestPortraitImage == null || guestPortraits == null || guestPortraits.Length == 0)
            {
                return;
            }

            Sprite chosen = guestPortraits[m_GuestIndex % guestPortraits.Length];
            m_GuestIndex = (m_GuestIndex + 1) % guestPortraits.Length;
            if (chosen != null)
            {
                guestPortraitImage.sprite = chosen;
            }
        }

        private void EnsureOrderSourcesResolved()
        {
            if (ServiceLocator.HasGlobal)
            {
                if (m_OrderBoard == null) ServiceLocator.Global.TryGet(out m_OrderBoard);
                if (m_MergeTable == null) ServiceLocator.Global.TryGet(out m_MergeTable);
                if (m_ScoreTracker == null) ServiceLocator.Global.TryGet(out m_ScoreTracker);
            }

            if (m_OrderBoard == null) m_OrderBoard = FindAnyObjectByType<OrderBoardController>(FindObjectsInactive.Include);
            if (m_MergeTable == null) m_MergeTable = FindAnyObjectByType<OrderTableMergeController>(FindObjectsInactive.Include);
            if (m_ScoreTracker == null) m_ScoreTracker = FindAnyObjectByType<ScoreHygieneTracker>(FindObjectsInactive.Include);

            if (!m_DirectEventsWired && m_OrderBoard != null && m_MergeTable != null && m_ScoreTracker != null)
            {
                m_DirectEventsWired = true;
                m_OrderBoard.OnOrderUpdated += SyncOrderAndMergeSlotsFromScene;
                m_MergeTable.OnMergeTableChanged += SyncOrderAndMergeSlotsFromScene;
                m_ScoreTracker.OnBinVisualStateChanged += SetTrashBinState;
            }
        }

        private void UnwireDirectSceneEvents()
        {
            if (!m_DirectEventsWired)
            {
                return;
            }

            m_DirectEventsWired = false;
            if (m_OrderBoard != null) m_OrderBoard.OnOrderUpdated -= SyncOrderAndMergeSlotsFromScene;
            if (m_MergeTable != null) m_MergeTable.OnMergeTableChanged -= SyncOrderAndMergeSlotsFromScene;
            if (m_ScoreTracker != null) m_ScoreTracker.OnBinVisualStateChanged -= SetTrashBinState;
        }

        private void SyncOrderAndMergeSlotsFromScene()
        {
            EnsureOrderSourcesResolved();

            if (m_OrderBoard != null)
            {
                IReadOnlyList<OrderItemSpec> items = m_OrderBoard.ActiveItems;
                for (int i = 0; i < 3; i++)
                {
                    if (i < items.Count)
                    {
                        SetOrderSlot(i, items[i].dish, items[i].starTier, m_OrderBoard.IsItemFulfilled(i), true);
                    }
                    else
                    {
                        SetOrderSlot(i, default, StarTier.OneStar, false, false);
                    }
                }
            }

            if (m_MergeTable != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    MergeSlotState slot = m_MergeTable.GetSlot(i);
                    SetMergeSlot(i, slot.Dish, slot.StarTier, slot.IsOccupied);
                }
            }
        }
    }
}
