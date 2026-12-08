using System;
using System.Collections.Generic;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "BoosterConfig", menuName = "Ottershi/Data/Booster Config")]
    public class BoosterConfigSO : ScriptableObject
    {
        [Serializable]
        public struct BoosterEntry
        {
            public BoosterType type;
            public string displayName;
            public string description;
            public float durationSeconds;
            public float cooldownSeconds;
            public int baseCrabCoinPrice;
            public int unlockLevel;
            public Sprite icon;
        }

        [Serializable]
        public struct BoosterBundleEntry
        {
            public BoosterBundleType bundleType;
            public string displayName;
            public int magnifierCount;
            public int reverseBeltCount;
            public int freezeCount;
            public int otterChefCount;
            [Range(0f, 90f)] public float discountPercent;
        }

        [Header("Boosters")]
        [SerializeField] private List<BoosterEntry> boosters = new();

        [Header("Bundles")]
        [SerializeField] private List<BoosterBundleEntry> bundles = new();

        [Header("Dynamic Pricing")]
        [SerializeField] private int standardDailyPurchases = 3;
        [SerializeField] private float extraPurchaseSurchargeRate = 0.10f;

        public IReadOnlyList<BoosterEntry> Boosters
        {
            get
            {
                EnsureDefaults();
                return boosters;
            }
        }

        public IReadOnlyList<BoosterBundleEntry> Bundles
        {
            get
            {
                EnsureDefaults();
                return bundles;
            }
        }

        public int StandardDailyPurchases => standardDailyPurchases;
        public float ExtraPurchaseSurchargeRate => extraPurchaseSurchargeRate;

        public static BoosterConfigSO CreateRuntimeFallback()
        {
            var config = CreateInstance<BoosterConfigSO>();
            config.PopulateRuntimeDefaults();
            return config;
        }

        public void PopulateRuntimeDefaults()
        {
            standardDailyPurchases = 3;
            extraPurchaseSurchargeRate = 0.10f;

            boosters.Clear();
            boosters.Add(new BoosterEntry
            {
                type = BoosterType.Magnifier,
                displayName = "Otter Magnifier",
                description = "Highlights all defective plates, hazards, and bombs in deep maroon for 5s.",
                durationSeconds = 5f,
                cooldownSeconds = 12f,
                baseCrabCoinPrice = 120,
                unlockLevel = 14
            });
            boosters.Add(new BoosterEntry
            {
                type = BoosterType.ReverseBelt,
                displayName = "Reverse Belt",
                description = "Rewinds all conveyor belts for 3s to recover missed orders.",
                durationSeconds = 3f,
                cooldownSeconds = 15f,
                baseCrabCoinPrice = 280,
                unlockLevel = 10
            });
            boosters.Add(new BoosterEntry
            {
                type = BoosterType.Freeze,
                displayName = "Freeze Belt",
                description = "Freezes all conveyor belts and timers for 5s.",
                durationSeconds = 5f,
                cooldownSeconds = 18f,
                baseCrabCoinPrice = 320,
                unlockLevel = 13
            });
            boosters.Add(new BoosterEntry
            {
                type = BoosterType.OtterChef,
                displayName = "Otter Chef",
                description = "Instantly clears 100% of defective plates, hazards, and bombs on screen.",
                durationSeconds = 0f,
                cooldownSeconds = 25f,
                baseCrabCoinPrice = 550,
                unlockLevel = 15
            });

            bundles.Clear();
            bundles.Add(new BoosterBundleEntry
            {
                bundleType = BoosterBundleType.StarterPack,
                displayName = "Starter Pack",
                magnifierCount = 3,
                reverseBeltCount = 2,
                freezeCount = 0,
                otterChefCount = 0,
                discountPercent = 20f
            });
            bundles.Add(new BoosterBundleEntry
            {
                bundleType = BoosterBundleType.SurvivalBundle,
                displayName = "Survival Bundle",
                magnifierCount = 0,
                reverseBeltCount = 2,
                freezeCount = 0,
                otterChefCount = 2,
                discountPercent = 0f
            });
        }

        public bool TryGetBooster(BoosterType type, out BoosterEntry entry)
        {
            EnsureDefaults();
            for (int i = 0; i < boosters.Count; i++)
            {
                if (boosters[i].type == type)
                {
                    entry = boosters[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public bool TryGetBundle(BoosterBundleType bundleType, out BoosterBundleEntry entry)
        {
            EnsureDefaults();
            for (int i = 0; i < bundles.Count; i++)
            {
                if (bundles[i].bundleType == bundleType)
                {
                    entry = bundles[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public int GetBaseUnitPrice(BoosterType type)
        {
            return TryGetBooster(type, out BoosterEntry entry) ? entry.baseCrabCoinPrice : 0;
        }

        public bool IsDynamicSurchargeActive(int dailyPurchaseCount)
        {
            return dailyPurchaseCount >= standardDailyPurchases;
        }

        public int ApplyDynamicPricing(int basePrice, int dailyPurchaseCount)
        {
            if (dailyPurchaseCount < standardDailyPurchases)
            {
                return basePrice;
            }

            return Mathf.RoundToInt(basePrice * (1f + extraPurchaseSurchargeRate));
        }

        public int GetUnitPrice(BoosterType type, int dailyPurchaseCount)
        {
            return ApplyDynamicPricing(GetBaseUnitPrice(type), dailyPurchaseCount);
        }

        public int GetBundlePrice(BoosterBundleType bundleType, int dailyPurchaseCount = 0)
        {
            if (!TryGetBundle(bundleType, out BoosterBundleEntry bundle))
            {
                return 0;
            }

            int rawSum =
                bundle.magnifierCount * GetBaseUnitPrice(BoosterType.Magnifier) +
                bundle.reverseBeltCount * GetBaseUnitPrice(BoosterType.ReverseBelt) +
                bundle.freezeCount * GetBaseUnitPrice(BoosterType.Freeze) +
                bundle.otterChefCount * GetBaseUnitPrice(BoosterType.OtterChef);

            int discounted = Mathf.RoundToInt(rawSum * (1f - bundle.discountPercent * 0.01f));
            return ApplyDynamicPricing(discounted, dailyPurchaseCount);
        }

        private void EnsureDefaults()
        {
            if (boosters == null)
            {
                boosters = new List<BoosterEntry>();
            }

            if (bundles == null)
            {
                bundles = new List<BoosterBundleEntry>();
            }

            if (boosters.Count == 0 || bundles.Count == 0)
            {
                PopulateRuntimeDefaults();
            }
        }
    }
}
