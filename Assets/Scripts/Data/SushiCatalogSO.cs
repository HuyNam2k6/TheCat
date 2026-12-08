using System;
using System.Collections.Generic;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "SushiCatalog", menuName = "Ottershi/Data/Sushi Catalog")]
    public class SushiCatalogSO : ScriptableObject, IDishCatalog
    {
        public readonly struct DishSpriteMapping
        {
            public readonly DishType DishType;
            public readonly string DisplayName;
            public readonly int BaseGold;
            public readonly bool IsGoldenSpecial;
            public readonly StarTier MinimumStarTier;
            public readonly string GoodSpriteFile;
            public readonly string DefectSpriteFile;

            public DishSpriteMapping(
                DishType dishType,
                string displayName,
                int baseGold,
                bool isGoldenSpecial,
                StarTier minimumStarTier,
                string goodSpriteFile,
                string defectSpriteFile)
            {
                DishType = dishType;
                DisplayName = displayName;
                BaseGold = baseGold;
                IsGoldenSpecial = isGoldenSpecial;
                MinimumStarTier = minimumStarTier;
                GoodSpriteFile = goodSpriteFile;
                DefectSpriteFile = defectSpriteFile;
            }
        }

        public static readonly DishSpriteMapping[] DefaultMappings =
        {
            new(DishType.SalmonNigiri, "Salmon Nigiri", 60, false, StarTier.OneStar, "Nigiri.png", "Nigiri mlc.png"),
            new(DishType.TunaNigiri, "Tuna Nigiri", 65, false, StarTier.OneStar, "Tuna.png", "Tuna nigiri mlc.png"),
            new(DishType.EbiNigiri, "Ebi Nigiri", 70, false, StarTier.OneStar, "Eibi.png", "Eibi mlc ch\u00A0y.png"),
            new(DishType.UnagiNigiri, "Unagi Nigiri", 80, false, StarTier.OneStar, "Luon.png", "Unagi nigiri thiu.png"),
            new(DishType.TamagoNigiri, "Tamago Nigiri", 55, false, StarTier.OneStar, "Tamago.png", "Tamago ch\u00A0y.png"),
            new(DishType.AvocadoMaki, "Avocado Maki", 50, false, StarTier.OneStar, "Avo.png", "Avocado Maki 1.png"),
            new(DishType.SalmonAvocadoRoll, "Salmon Avocado Roll", 90, false, StarTier.OneStar, "Salmon roll.png", "Salmon Avocado Roll runi b\u0192u.png"),
            new(DishType.SesameCaliforniaRoll, "Sesame California Roll", 85, false, StarTier.OneStar, "Seasame.png", "Sesame California Roll lri hpt.png"),
            new(DishType.TobikoRoll, "Tobiko Roll", 95, false, StarTier.OneStar, "Roll.png", "Tobiko Roll lri lem trjng c\u00A0.png"),
            new(DishType.IkuraGunkan, "Ikura Gunkan", 100, false, StarTier.OneStar, "Trjng c\u00A0.png", "Ikura Gunkan trjng L(ri)GBT.png"),
            new(DishType.GoldenSushi, "Golden Sushi", 250, true, StarTier.ThreeStar, "Nigiri.png", "Nigiri mlc.png")
        };

        [SerializeField] private Sprite defaultPlateSprite;
        [SerializeField] private List<SushiDishSO> dishes = new();

        private readonly Dictionary<DishType, SushiDishSO> m_Lookup = new(16);
        private bool m_LookupBuilt;

        public IReadOnlyList<SushiDishSO> Dishes
        {
            get
            {
                EnsureDefaults();
                return dishes;
            }
        }

        public static SushiCatalogSO CreateRuntimeFallback()
        {
            var catalog = CreateInstance<SushiCatalogSO>();
            catalog.PopulateRuntimeDefaults();
            return catalog;
        }

        public void PopulateRuntimeDefaults()
        {
            dishes.Clear();
            for (int i = 0; i < DefaultMappings.Length; i++)
            {
                DishSpriteMapping map = DefaultMappings[i];
                var dishSO = CreateInstance<SushiDishSO>();
                dishSO.name = map.DishType.ToString();
                dishSO.Initialize(
                    map.DishType,
                    map.DisplayName,
                    map.BaseGold,
                    map.IsGoldenSpecial,
                    map.MinimumStarTier,
                    null,
                    null,
                    defaultPlateSprite);
                dishes.Add(dishSO);
            }

            RebuildLookup();
        }

        public void SetDefaultPlateSprite(Sprite plateSprite)
        {
            defaultPlateSprite = plateSprite;
        }

        public void SetDishes(List<SushiDishSO> dishList)
        {
            dishes = dishList ?? new List<SushiDishSO>();
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            m_Lookup.Clear();
            for (int i = 0; i < dishes.Count; i++)
            {
                SushiDishSO item = dishes[i];
                if (item != null)
                {
                    m_Lookup[item.DishType] = item;
                }
            }

            m_LookupBuilt = true;
        }

        public bool TryGetDish(DishType dish, out SushiDishSO dishSO)
        {
            EnsureDefaults();
            return m_Lookup.TryGetValue(dish, out dishSO);
        }

        public bool TryGetDishVisuals(DishType dish, out Sprite goodSprite, out Sprite defectSprite, out int baseGold)
        {
            if (TryGetDish(dish, out SushiDishSO dishSO))
            {
                goodSprite = dishSO.GoodSprite;
                defectSprite = dishSO.DefectSprite;
                baseGold = dishSO.BaseGold;
                return true;
            }

            goodSprite = null;
            defectSprite = null;
            baseGold = 60;
            return false;
        }

        public Sprite GetPlateSprite()
        {
            if (defaultPlateSprite != null)
            {
                return defaultPlateSprite;
            }

            EnsureDefaults();
            for (int i = 0; i < dishes.Count; i++)
            {
                if (dishes[i] != null && dishes[i].PlateSprite != null)
                {
                    return dishes[i].PlateSprite;
                }
            }

            return null;
        }

        public int GetGoldForStar(DishType dish, StarTier starTier)
        {
            return TryGetDish(dish, out SushiDishSO dishSO)
                ? dishSO.GetGoldForStar(starTier)
                : Mathf.RoundToInt(60 * GetDefaultMultiplier(starTier));
        }

        public static float GetDefaultMultiplier(StarTier starTier) => starTier switch
        {
            StarTier.OneStar => 1f,
            StarTier.TwoStar => 2f,
            StarTier.ThreeStar => 3.5f,
            _ => 1f
        };

        private void OnEnable()
        {
            m_LookupBuilt = false;
        }

        private void EnsureDefaults()
        {
            if (dishes == null)
            {
                dishes = new List<SushiDishSO>();
            }

            if (dishes.Count == 0)
            {
                PopulateRuntimeDefaults();
                return;
            }

            if (!m_LookupBuilt)
            {
                RebuildLookup();
            }
        }
    }
}
