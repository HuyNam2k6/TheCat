using System.Collections.Generic;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "DefectCatalog", menuName = "Ottershi/Data/Defect Catalog")]
    public class DefectCatalogSO : ScriptableObject
    {
        public readonly struct DefectDefinition
        {
            public readonly DefectCategory Category;
            public readonly DefectClass Class;
            public readonly string Id;
            public readonly string Title;
            public readonly string Description;
            public readonly int MinLevel;
            public readonly int HygienePenalty;
            public readonly int GoldPenalty;
            public readonly bool BreaksCombo;
            public readonly bool IsBomb;
            public readonly float BombFuseSeconds;

            public DefectDefinition(
                DefectCategory category,
                DefectClass defectClass,
                string id,
                string title,
                string description,
                int minLevel,
                int hygienePenalty,
                int goldPenalty,
                bool breaksCombo = true,
                bool isBomb = false,
                float bombFuseSeconds = 8f)
            {
                Category = category;
                Class = defectClass;
                Id = id;
                Title = title;
                Description = description;
                MinLevel = minLevel;
                HygienePenalty = hygienePenalty;
                GoldPenalty = goldPenalty;
                BreaksCombo = breaksCombo;
                IsBomb = isBomb;
                BombFuseSeconds = bombFuseSeconds;
            }
        }

        public static readonly DefectDefinition[] DefaultDefinitions =
        {
            // Group A: Ingredient
            new(DefectCategory.A, DefectClass.C1, "A_C1", "Burnt Rice & Discolored Fish", "Charred rice or gray-tinted salmon/tuna.", 1, 30, 50),
            new(DefectCategory.A, DefectClass.C2, "A_C2", "Missing Wasabi & Torn Nori", "Wasabi omitted or ripped nori exposing rice.", 7, 40, 80),
            new(DefectCategory.A, DefectClass.C3, "A_C3", "Wrong Leaf & Subtle Spoilage", "Chili/perilla swap or micro-mold under sauce.", 18, 50, 120),

            // Group B: Preparation
            new(DefectCategory.B, DefectClass.C1, "B_C1", "Loose Roll & Count Error", "California roll falling apart or wrong piece count.", 1, 30, 50),
            new(DefectCategory.B, DefectClass.C2, "B_C2", "Missing Topping & Rough Cut", "Missing ikura/sesame or uneven sashimi slice.", 7, 40, 80),
            new(DefectCategory.B, DefectClass.C3, "B_C3", "Camouflaged Pepper & Micro-Size", "Black pepper instead of sesame or tiny fish cut.", 18, 50, 120),

            // Group C: Presentation
            new(DefectCategory.C, DefectClass.C1, "C_C1", "Cracked & Dirty Plate", "Chipped ceramic edge, flies, or smeared grease.", 1, 30, 50),
            new(DefectCategory.C, DefectClass.C2, "C_C2", "Tilted Sushi & Missing Shiso", "Toppled nigiri or missing Japanese leaf divider.", 7, 40, 80),
            new(DefectCategory.C, DefectClass.C3, "C_C3", "Micro-Crack & Wilted Garnish", "Hairline glaze fracture or wilted lemon/flower.", 18, 50, 120),

            // Group D: Hazard / Foreign Objects (Lv18+)
            new(DefectCategory.D, DefectClass.C1, "D_C1", "Fish Bone & Eggshell Hazard", "Sharp bone or eggshell embedded in dish.", 18, 100, 250),
            new(DefectCategory.D, DefectClass.C2, "D_C2", "Nori Debris & Chili Trap", "Inedible nori scrap or hidden chili trap.", 18, 100, 250),
            new(DefectCategory.D, DefectClass.C3, "D_C3", "Clear Plastic & Grit Hazard", "Transparent plastic shard or stone grit.", 18, 100, 250),

            // Group E: Boss Traps & Timed Bomb (8s)
            new(DefectCategory.E, DefectClass.C1, "E_C1", "Empty Trap Plate", "Boss Mei decoy empty plate.", 17, 40, 100),
            new(DefectCategory.E, DefectClass.C2, "E_C2", "Plastic & Fake Sushi Trap", "Boss Mei plastic/fake sushi decoy.", 17, 50, 120),
            new(DefectCategory.E, DefectClass.C3, "E_C3", "Timed Bomb (8s)", "8-second timed bomb; explodes for heavy Gold & Hygiene loss.", 19, 50, 200, true, true, 8f)
        };

        public const float DefaultBombDurationSeconds = 8f;

        [SerializeField] private List<DefectSO> defects = new();

        public IReadOnlyList<DefectSO> Defects
        {
            get
            {
                EnsureDefaults();
                return defects;
            }
        }

        public static DefectCatalogSO CreateRuntimeFallback()
        {
            var catalog = CreateInstance<DefectCatalogSO>();
            catalog.PopulateRuntimeDefaults();
            return catalog;
        }

        public void PopulateRuntimeDefaults()
        {
            defects.Clear();
            for (int i = 0; i < DefaultDefinitions.Length; i++)
            {
                DefectDefinition def = DefaultDefinitions[i];
                var so = CreateInstance<DefectSO>();
                so.name = def.Id;
                so.Initialize(
                    def.Category,
                    def.Class,
                    def.Id,
                    def.Title,
                    def.Description,
                    def.MinLevel,
                    def.HygienePenalty,
                    def.GoldPenalty,
                    def.BreaksCombo,
                    def.IsBomb,
                    def.BombFuseSeconds);
                defects.Add(so);
            }
        }

        public void SetDefects(List<DefectSO> defectList)
        {
            defects = defectList ?? new List<DefectSO>();
        }

        public bool TryGetDefect(DefectCategory category, DefectClass defectClass, out DefectSO defect)
        {
            EnsureDefaults();
            for (int i = 0; i < defects.Count; i++)
            {
                DefectSO item = defects[i];
                if (item != null && item.Category == category && item.DefectClass == defectClass)
                {
                    defect = item;
                    return true;
                }
            }

            defect = null;
            return false;
        }

        public void GetPenalties(
            DefectCategory category,
            DefectClass defectClass,
            out int hygienePenalty,
            out int goldPenalty,
            out bool breaksCombo)
        {
            if (category == DefectCategory.None)
            {
                hygienePenalty = 0;
                goldPenalty = 0;
                breaksCombo = false;
                return;
            }

            if (TryGetDefect(category, defectClass, out DefectSO defect))
            {
                hygienePenalty = defect.HygienePenalty;
                goldPenalty = defect.GoldPenalty;
                breaksCombo = defect.BreaksCombo;
                return;
            }

            if (category == DefectCategory.D)
            {
                hygienePenalty = 100;
                goldPenalty = 250;
                breaksCombo = true;
                return;
            }

            if (category == DefectCategory.E && defectClass == DefectClass.C3)
            {
                hygienePenalty = 50;
                goldPenalty = 200;
                breaksCombo = true;
                return;
            }

            hygienePenalty = defectClass == DefectClass.C3 ? 50 : (defectClass == DefectClass.C2 ? 40 : 30);
            goldPenalty = defectClass == DefectClass.C3 ? 120 : (defectClass == DefectClass.C2 ? 80 : 50);
            breaksCombo = true;
        }

        public int GetEligibleDefects(int levelNumber, List<DefectSO> buffer)
        {
            if (buffer == null)
            {
                return 0;
            }

            EnsureDefaults();
            buffer.Clear();
            for (int i = 0; i < defects.Count; i++)
            {
                DefectSO item = defects[i];
                if (item != null && levelNumber >= item.MinLevel)
                {
                    buffer.Add(item);
                }
            }

            return buffer.Count;
        }

        private void EnsureDefaults()
        {
            if (defects == null)
            {
                defects = new List<DefectSO>();
            }

            if (defects.Count == 0)
            {
                PopulateRuntimeDefaults();
            }
        }
    }
}
