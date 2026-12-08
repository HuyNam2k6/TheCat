using System;
using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.Timers;
using Ottershi.Core;
using Ottershi.Data;
using UnityEngine;

namespace Ottershi.Gameplay.Meta
{
    public readonly struct BoosterDefinition
    {
        public readonly BoosterType Type;
        public readonly float DurationSeconds;
        public readonly float CooldownSeconds;
        public readonly int BaseCrabCoinPrice;

        public BoosterDefinition(
            BoosterType type,
            float durationSeconds,
            float cooldownSeconds,
            int baseCrabCoinPrice)
        {
            Type = type;
            DurationSeconds = durationSeconds;
            CooldownSeconds = cooldownSeconds;
            BaseCrabCoinPrice = baseCrabCoinPrice;
        }
    }

    /// <summary>
    /// Pure C# Booster runtime, Shop (Crab Coins + Bundles + Dynamic Pricing), and Otty Skin model.
    /// Driven by <see cref="BoosterConfigSO"/> and <see cref="OttySkinConfigSO"/> at runtime.
    /// </summary>
    public sealed class BoosterShopModel
    {
        public const int BoosterCount = 4;
        public const int SkinCount = 5;
        public const int DefaultDynamicPricingThreshold = 3;
        public const float DefaultDynamicPricingMultiplier = 1.10f;
        public const float DefaultStarterPackDiscountMultiplier = 0.80f;

        private readonly BoosterDefinition[] m_Definitions =
        {
            new(BoosterType.Magnifier, 5f, 12f, 120),
            new(BoosterType.ReverseBelt, 3f, 15f, 280),
            new(BoosterType.Freeze, 5f, 18f, 320),
            new(BoosterType.OtterChef, 0f, 25f, 550)
        };

        private readonly int[] m_SkinPrices =
        {
            0,    // DefaultChef
            400,  // Banana (matches OttySkinConfigSO)
            800,  // RainbowUnicorn
            600,  // GrayUnicorn
            1000  // PastryChef
        };

        private int m_DynamicPricingThreshold = DefaultDynamicPricingThreshold;
        private float m_DynamicPricingMultiplier = DefaultDynamicPricingMultiplier;
        private float m_StarterPackDiscountMultiplier = DefaultStarterPackDiscountMultiplier;

        private readonly int[] m_Stocks = new int[BoosterCount];
        private readonly CountdownTimer[] m_CooldownTimers = new CountdownTimer[BoosterCount];

        public int Gold { get; private set; }
        public int CrabCoins { get; private set; }
        public int DailyPurchaseCount { get; private set; }
        public string LastPurchaseDateUtc { get; private set; } = string.Empty;
        public int UnlockedSkinMask { get; private set; } = 1; // DefaultChef always unlocked
        public OttySkinId SelectedSkin { get; private set; } = OttySkinId.DefaultChef;

        public BoosterShopModel(
            int initialCrabCoins = 0,
            int initialMagnifier = 1,
            int initialReverse = 1,
            int initialFreeze = 1,
            int initialOtterChef = 1,
            bool autoRegisterTimers = false)
        {
            CrabCoins = Math.Max(0, initialCrabCoins);
            m_Stocks[(int)BoosterType.Magnifier] = Math.Max(0, initialMagnifier);
            m_Stocks[(int)BoosterType.ReverseBelt] = Math.Max(0, initialReverse);
            m_Stocks[(int)BoosterType.Freeze] = Math.Max(0, initialFreeze);
            m_Stocks[(int)BoosterType.OtterChef] = Math.Max(0, initialOtterChef);

            for (int i = 0; i < BoosterCount; i++)
            {
                m_CooldownTimers[i] = new CountdownTimer(
                    m_Definitions[i].CooldownSeconds,
                    useUnscaledTime: false,
                    autoRegister: autoRegisterTimers);
                m_CooldownTimers[i].Stop();
                m_CooldownTimers[i].Reset(0f);
            }
        }

        public void ApplyConfigs(BoosterConfigSO boosterCfg, OttySkinConfigSO skinCfg)
        {
            if (boosterCfg != null)
            {
                m_DynamicPricingThreshold = Math.Max(1, boosterCfg.StandardDailyPurchases);
                m_DynamicPricingMultiplier = 1f + Math.Max(0f, boosterCfg.ExtraPurchaseSurchargeRate);

                IReadOnlyList<BoosterConfigSO.BoosterEntry> entries = boosterCfg.Boosters;
                for (int i = 0; i < entries.Count; i++)
                {
                    BoosterConfigSO.BoosterEntry e = entries[i];
                    int idx = (int)e.type;
                    if ((uint)idx < BoosterCount)
                    {
                        m_Definitions[idx] = new BoosterDefinition(
                            e.type,
                            e.durationSeconds,
                            e.cooldownSeconds,
                            e.baseCrabCoinPrice);
                    }
                }

                IReadOnlyList<BoosterConfigSO.BoosterBundleEntry> bundles = boosterCfg.Bundles;
                for (int i = 0; i < bundles.Count; i++)
                {
                    if (bundles[i].bundleType == BoosterBundleType.StarterPack)
                    {
                        m_StarterPackDiscountMultiplier = Mathf.Clamp01(1f - bundles[i].discountPercent * 0.01f);
                    }
                }
            }

            if (skinCfg != null)
            {
                IReadOnlyList<OttySkinConfigSO.OttySkinEntry> skins = skinCfg.Skins;
                for (int i = 0; i < skins.Count; i++)
                {
                    OttySkinConfigSO.OttySkinEntry s = skins[i];
                    int idx = (int)s.skinId;
                    if ((uint)idx < SkinCount)
                    {
                        m_SkinPrices[idx] = Math.Max(0, s.unlockCostCrabCoins);
                    }
                }
            }
        }

        public BoosterDefinition GetDefinition(BoosterType type) => m_Definitions[(int)type];

        public int GetStock(BoosterType type) => m_Stocks[(int)type];

        public float GetCooldownDuration(BoosterType type) => m_Definitions[(int)type].CooldownSeconds;

        public float GetCooldownRemaining(BoosterType type)
        {
            CountdownTimer timer = m_CooldownTimers[(int)type];
            return timer.IsRunning ? Math.Max(0f, timer.CurrentTime) : 0f;
        }

        public bool TryActivate(BoosterType type, out BoosterActivatedEvent activatedEvent)
        {
            int idx = (int)type;
            CountdownTimer timer = m_CooldownTimers[idx];
            if (m_Stocks[idx] <= 0 || (timer.IsRunning && timer.CurrentTime > 0f))
            {
                activatedEvent = default;
                return false;
            }

            m_Stocks[idx]--;
            float cooldown = m_Definitions[idx].CooldownSeconds;
            timer.Reset(cooldown);
            timer.Start();

            activatedEvent = new BoosterActivatedEvent(
                type,
                m_Definitions[idx].DurationSeconds,
                m_Stocks[idx]);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            for (int i = 0; i < BoosterCount; i++)
            {
                if (m_CooldownTimers[i].IsRunning)
                {
                    m_CooldownTimers[i].Tick(deltaTime);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            for (int i = 0; i < BoosterCount; i++)
            {
                if (paused)
                {
                    m_CooldownTimers[i].Pause();
                }
                else
                {
                    m_CooldownTimers[i].Resume();
                }
            }
        }

        public void ResetCooldowns()
        {
            for (int i = 0; i < BoosterCount; i++)
            {
                m_CooldownTimers[i].Stop();
                m_CooldownTimers[i].Reset(0f);
            }
        }

        public void AddCurrency(int goldDelta, int crabCoinsDelta)
        {
            Gold = Math.Max(0, Gold + goldDelta);
            CrabCoins = Math.Max(0, CrabCoins + crabCoinsDelta);
        }

        public void SetCurrency(int gold, int crabCoins)
        {
            Gold = Math.Max(0, gold);
            CrabCoins = Math.Max(0, crabCoins);
        }

        public void RefreshDailyWindow(DateTime nowLocal)
        {
            string todayKey = nowLocal.ToString("yyyy-MM-dd");
            if (!string.Equals(LastPurchaseDateUtc, todayKey, StringComparison.Ordinal))
            {
                LastPurchaseDateUtc = todayKey;
                DailyPurchaseCount = 0;
            }
        }

        public bool IsDynamicPricingActive(DateTime nowLocal)
        {
            RefreshDailyWindow(nowLocal);
            return DailyPurchaseCount >= m_DynamicPricingThreshold;
        }

        public int GetCurrentBoosterPrice(BoosterType type, DateTime nowLocal)
        {
            int basePrice = m_Definitions[(int)type].BaseCrabCoinPrice;
            return ApplyDynamicPricing(basePrice, nowLocal);
        }

        public int GetBundlePrice(BoosterBundleType bundle, DateTime nowLocal)
        {
            int basePrice = bundle switch
            {
                BoosterBundleType.StarterPack => Mathf.RoundToInt(
                    (3 * m_Definitions[(int)BoosterType.Magnifier].BaseCrabCoinPrice +
                     2 * m_Definitions[(int)BoosterType.ReverseBelt].BaseCrabCoinPrice) *
                    m_StarterPackDiscountMultiplier),
                BoosterBundleType.SurvivalBundle =>
                    2 * m_Definitions[(int)BoosterType.ReverseBelt].BaseCrabCoinPrice +
                    2 * m_Definitions[(int)BoosterType.OtterChef].BaseCrabCoinPrice,
                _ => 0
            };

            return ApplyDynamicPricing(basePrice, nowLocal);
        }

        public bool TryBuyBooster(BoosterType type, DateTime nowLocal)
        {
            int price = GetCurrentBoosterPrice(type, nowLocal);
            if (CrabCoins < price)
            {
                return false;
            }

            CrabCoins -= price;
            m_Stocks[(int)type]++;
            DailyPurchaseCount++;
            return true;
        }

        public bool TryBuyBundle(BoosterBundleType bundle, DateTime nowLocal)
        {
            int price = GetBundlePrice(bundle, nowLocal);
            if (price <= 0 || CrabCoins < price)
            {
                return false;
            }

            CrabCoins -= price;
            switch (bundle)
            {
                case BoosterBundleType.StarterPack:
                    m_Stocks[(int)BoosterType.Magnifier] += 3;
                    m_Stocks[(int)BoosterType.ReverseBelt] += 2;
                    break;
                case BoosterBundleType.SurvivalBundle:
                    m_Stocks[(int)BoosterType.ReverseBelt] += 2;
                    m_Stocks[(int)BoosterType.OtterChef] += 2;
                    break;
                default:
                    return false;
            }

            DailyPurchaseCount++;
            return true;
        }

        public int GetSkinPrice(OttySkinId skin)
        {
            int idx = (int)skin;
            return (uint)idx < (uint)m_SkinPrices.Length ? m_SkinPrices[idx] : 0;
        }

        public bool IsSkinUnlocked(OttySkinId skin)
        {
            int bit = 1 << (int)skin;
            return (UnlockedSkinMask & bit) != 0;
        }

        public bool TryUnlockSkin(OttySkinId skin)
        {
            if (IsSkinUnlocked(skin))
            {
                return true;
            }

            int price = GetSkinPrice(skin);
            if (CrabCoins < price)
            {
                return false;
            }

            CrabCoins -= price;
            UnlockedSkinMask |= 1 << (int)skin;
            return true;
        }

        public bool TryEquipSkin(OttySkinId skin)
        {
            if (!IsSkinUnlocked(skin))
            {
                return false;
            }

            SelectedSkin = skin;
            return true;
        }

        public void CopyStocksTo(int[] destination)
        {
            if (destination == null)
            {
                return;
            }

            int len = Math.Min(BoosterCount, destination.Length);
            for (int i = 0; i < len; i++)
            {
                destination[i] = m_Stocks[i];
            }
        }

        public void RestoreState(
            int totalGold,
            int totalCrabCoins,
            int[] boosterStocks,
            int dailyPurchaseCount,
            string lastPurchaseDateUtc,
            int unlockedSkinMask,
            OttySkinId selectedSkin)
        {
            Gold = Math.Max(0, totalGold);
            CrabCoins = Math.Max(0, totalCrabCoins);

            if (boosterStocks != null)
            {
                int len = Math.Min(BoosterCount, boosterStocks.Length);
                for (int i = 0; i < len; i++)
                {
                    m_Stocks[i] = Math.Max(0, boosterStocks[i]);
                }
            }

            DailyPurchaseCount = Math.Max(0, dailyPurchaseCount);
            LastPurchaseDateUtc = lastPurchaseDateUtc ?? string.Empty;
            UnlockedSkinMask = unlockedSkinMask | 1; // Guarantee DefaultChef unlocked
            SelectedSkin = IsSkinUnlocked(selectedSkin) ? selectedSkin : OttySkinId.DefaultChef;
        }

        private int ApplyDynamicPricing(int basePrice, DateTime nowLocal)
        {
            if (!IsDynamicPricingActive(nowLocal))
            {
                return basePrice;
            }

            return Mathf.CeilToInt(basePrice * m_DynamicPricingMultiplier);
        }
    }

    public sealed class BoosterShopAndRuntime : MonoBehaviour, IBoosterRuntime
    {
        [SerializeField] private int m_InitialCrabCoins = 500;
        [SerializeField] private int m_InitialMagnifierStock = 2;
        [SerializeField] private int m_InitialReverseStock = 2;
        [SerializeField] private int m_InitialFreezeStock = 2;
        [SerializeField] private int m_InitialOtterChefStock = 1;

        private BoosterShopModel m_Model;
        private bool m_ConfigsSynced;
        private bool m_RewardCreditedForCurrentRun;
        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseChangedBinding;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;

        public BoosterShopModel Model
        {
            get
            {
                EnsureInitialized();
                return m_Model;
            }
        }

        public int CrabCoins => Model.CrabCoins;
        public int Gold => Model.Gold;
        public OttySkinId SelectedSkin => Model.SelectedSkin;
        public int UnlockedSkinMask => Model.UnlockedSkinMask;
        public int DailyPurchaseCount => Model.DailyPurchaseCount;
        public string LastPurchaseDateUtc => Model.LastPurchaseDateUtc;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (m_Model != null)
            {
                SyncConfigsFromLocator();
                return;
            }

            m_Model = new BoosterShopModel(
                m_InitialCrabCoins,
                m_InitialMagnifierStock,
                m_InitialReverseStock,
                m_InitialFreezeStock,
                m_InitialOtterChefStock,
                autoRegisterTimers: false);

            SyncConfigsFromLocator();

            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(_ =>
            {
                m_RewardCreditedForCurrentRun = false;
                m_Model.ResetCooldowns();
            });
            m_PhaseChangedBinding = new EventBinding<LevelPhaseChangedEvent>(e => m_Model.SetPaused(e.Current == LevelPhase.Paused));
            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(HandleLevelEnded);
        }

        private void SyncConfigsFromLocator()
        {
            if (m_ConfigsSynced || !ServiceLocator.HasGlobal)
            {
                return;
            }

            ServiceLocator.Global.TryGet(out BoosterConfigSO boosterCfg);
            ServiceLocator.Global.TryGet(out OttySkinConfigSO skinCfg);
            if (boosterCfg != null || skinCfg != null)
            {
                m_Model.ApplyConfigs(boosterCfg, skinCfg);
                m_ConfigsSynced = boosterCfg != null && skinCfg != null;
            }
        }

        private void OnEnable()
        {
            EnsureInitialized();
            ServiceLocator.Global.Register<IBoosterRuntime>(this, overwrite: true);
            ServiceLocator.Global.Register(this, overwrite: true);

            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseChangedBinding);
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseChangedBinding);
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);

            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<IBoosterRuntime>();
                ServiceLocator.Global.Unregister<BoosterShopAndRuntime>();
            }
        }

        private void Update()
        {
            m_Model.Tick(Time.deltaTime);
        }

        public int GetStock(BoosterType type) => Model.GetStock(type);
        public float GetCooldownRemaining(BoosterType type) => Model.GetCooldownRemaining(type);
        public float GetCooldownDuration(BoosterType type) => Model.GetCooldownDuration(type);

        public bool TryActivate(BoosterType type)
        {
            EnsureInitialized();
            if (!m_Model.TryActivate(type, out BoosterActivatedEvent evt))
            {
                return false;
            }

            EventBus<BoosterActivatedEvent>.Raise(evt);
            return true;
        }

        public int GetCurrentBoosterPrice(BoosterType type) => Model.GetCurrentBoosterPrice(type, DateTime.Now);
        public int GetBundlePrice(BoosterBundleType bundle) => Model.GetBundlePrice(bundle, DateTime.Now);
        public bool IsDynamicPricingActive() => Model.IsDynamicPricingActive(DateTime.Now);
        public bool IsSkinUnlocked(OttySkinId skin) => Model.IsSkinUnlocked(skin);
        public int GetSkinPrice(OttySkinId skin) => Model.GetSkinPrice(skin);

        public bool TryBuyBooster(BoosterType type)
        {
            EnsureInitialized();
            if (!m_Model.TryBuyBooster(type, DateTime.Now))
            {
                return false;
            }

            RaiseCurrencyChanged();
            return true;
        }

        public bool TryBuyBundle(BoosterBundleType bundle)
        {
            EnsureInitialized();
            if (!m_Model.TryBuyBundle(bundle, DateTime.Now))
            {
                return false;
            }

            RaiseCurrencyChanged();
            return true;
        }

        public bool TryUnlockAndEquipSkin(OttySkinId skin)
        {
            EnsureInitialized();
            bool wasUnlocked = m_Model.IsSkinUnlocked(skin);
            if (!m_Model.TryUnlockSkin(skin))
            {
                return false;
            }

            if (!wasUnlocked)
            {
                RaiseCurrencyChanged();
            }

            if (m_Model.TryEquipSkin(skin))
            {
                EventBus<OttySkinChangedEvent>.Raise(new OttySkinChangedEvent(skin));
                return true;
            }

            return false;
        }

        public bool TryEquipSkin(OttySkinId skin)
        {
            EnsureInitialized();
            if (!m_Model.TryEquipSkin(skin))
            {
                return false;
            }

            EventBus<OttySkinChangedEvent>.Raise(new OttySkinChangedEvent(skin));
            return true;
        }

        public void ApplyLevelRewardOnce(in LevelEndedEvent evt)
        {
            EnsureInitialized();
            if (m_RewardCreditedForCurrentRun)
            {
                return;
            }

            m_RewardCreditedForCurrentRun = true;
            if (evt.Passed && (evt.CrabCoinsEarned > 0 || evt.FinalScore > 0))
            {
                m_Model.AddCurrency(evt.FinalScore, evt.CrabCoinsEarned);
                RaiseCurrencyChanged();
            }
        }

        private void HandleLevelEnded(LevelEndedEvent evt)
        {
            ApplyLevelRewardOnce(in evt);
        }

        private void RaiseCurrencyChanged()
        {
            EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent(m_Model.Gold, m_Model.CrabCoins));
        }
    }
}
