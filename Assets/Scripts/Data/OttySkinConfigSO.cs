using System;
using System.Collections.Generic;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "OttySkinConfig", menuName = "Ottershi/Data/Otty Skin Config")]
    public class OttySkinConfigSO : ScriptableObject
    {
        [Serializable]
        public struct OttySkinEntry
        {
            public OttySkinId skinId;
            public string displayName;
            public int unlockCostCrabCoins;
            public Color fallbackTint;

            [Header("6 Expression Sprites")]
            public Sprite neutralSprite;
            public Sprite happySprite;
            public Sprite excitedSprite;
            public Sprite surprisedSprite;
            public Sprite sweatingSprite;
            public Sprite cryingSprite;

            public Sprite GetExpressionSprite(OttyExpression expression) => expression switch
            {
                OttyExpression.Neutral => neutralSprite,
                OttyExpression.Happy => happySprite,
                OttyExpression.Excited => excitedSprite,
                OttyExpression.Surprised => surprisedSprite,
                OttyExpression.Sweating => sweatingSprite,
                OttyExpression.Crying => cryingSprite,
                _ => neutralSprite
            };
        }

        [SerializeField] private List<OttySkinEntry> skins = new();

        public IReadOnlyList<OttySkinEntry> Skins
        {
            get
            {
                EnsureDefaults();
                return skins;
            }
        }

        public static OttySkinConfigSO CreateRuntimeFallback()
        {
            var config = CreateInstance<OttySkinConfigSO>();
            config.PopulateRuntimeDefaults();
            return config;
        }

        public void PopulateRuntimeDefaults()
        {
            skins.Clear();
            skins.Add(new OttySkinEntry
            {
                skinId = OttySkinId.DefaultChef,
                displayName = "Sushi Chef Otty",
                unlockCostCrabCoins = 0,
                fallbackTint = Color.white
            });
            skins.Add(new OttySkinEntry
            {
                skinId = OttySkinId.Banana,
                displayName = "Banana Otty",
                unlockCostCrabCoins = 400,
                fallbackTint = new Color(1.00f, 0.89f, 0.34f, 1f)
            });
            skins.Add(new OttySkinEntry
            {
                skinId = OttySkinId.RainbowUnicorn,
                displayName = "Rainbow Unicorn Otty",
                unlockCostCrabCoins = 800,
                fallbackTint = new Color(0.95f, 0.72f, 0.96f, 1f)
            });
            skins.Add(new OttySkinEntry
            {
                skinId = OttySkinId.GrayUnicorn,
                displayName = "Monochrome Unicorn Otty",
                unlockCostCrabCoins = 600,
                fallbackTint = new Color(0.70f, 0.72f, 0.75f, 1f)
            });
            skins.Add(new OttySkinEntry
            {
                skinId = OttySkinId.PastryChef,
                displayName = "Pastry Chef Otty",
                unlockCostCrabCoins = 1000,
                fallbackTint = new Color(1.00f, 0.95f, 0.85f, 1f)
            });
        }

        public bool TryGetSkin(OttySkinId skinId, out OttySkinEntry entry)
        {
            EnsureDefaults();
            for (int i = 0; i < skins.Count; i++)
            {
                if (skins[i].skinId == skinId)
                {
                    entry = skins[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public Sprite GetExpressionSprite(OttySkinId skinId, OttyExpression expression)
        {
            if (TryGetSkin(skinId, out OttySkinEntry entry))
            {
                Sprite sprite = entry.GetExpressionSprite(expression);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            if (skinId != OttySkinId.DefaultChef && TryGetSkin(OttySkinId.DefaultChef, out OttySkinEntry fallback))
            {
                return fallback.GetExpressionSprite(expression);
            }

            return null;
        }

        public int GetUnlockCost(OttySkinId skinId)
        {
            return TryGetSkin(skinId, out OttySkinEntry entry) ? entry.unlockCostCrabCoins : 0;
        }

        private void EnsureDefaults()
        {
            if (skins == null)
            {
                skins = new List<OttySkinEntry>();
            }

            if (skins.Count == 0)
            {
                PopulateRuntimeDefaults();
            }
        }
    }
}
