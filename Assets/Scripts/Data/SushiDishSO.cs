using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "SushiDish", menuName = "Ottershi/Data/Sushi Dish")]
    public class SushiDishSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private DishType dishType;
        [SerializeField] private string displayName;

        [Header("Economy & Stars")]
        [SerializeField] private int baseGold = 60;
        [SerializeField] private float oneStarMultiplier = 1f;
        [SerializeField] private float twoStarMultiplier = 2f;
        [SerializeField] private float threeStarMultiplier = 3.5f;
        [SerializeField] private bool isGoldenSpecial;
        [SerializeField] private StarTier minimumStarTier = StarTier.OneStar;

        [Header("Visuals")]
        [SerializeField] private Sprite goodSprite;
        [SerializeField] private Sprite defectSprite;
        [SerializeField] private Sprite plateSprite;

        public DishType DishType => dishType;
        public string DisplayName => displayName;
        public int BaseGold => baseGold;
        public float OneStarMultiplier => oneStarMultiplier;
        public float TwoStarMultiplier => twoStarMultiplier;
        public float ThreeStarMultiplier => threeStarMultiplier;
        public bool IsGoldenSpecial => isGoldenSpecial;
        public StarTier MinimumStarTier => minimumStarTier;
        public Sprite GoodSprite => goodSprite;
        public Sprite DefectSprite => defectSprite;
        public Sprite PlateSprite => plateSprite;

        public void Initialize(
            DishType type,
            string dishDisplayName,
            int gold,
            bool goldenSpecial = false,
            StarTier minStar = StarTier.OneStar,
            Sprite good = null,
            Sprite defect = null,
            Sprite plate = null,
            float mult1 = 1f,
            float mult2 = 2f,
            float mult3 = 3.5f)
        {
            dishType = type;
            displayName = dishDisplayName;
            baseGold = gold;
            isGoldenSpecial = goldenSpecial;
            minimumStarTier = minStar;
            goodSprite = good;
            defectSprite = defect;
            plateSprite = plate;
            oneStarMultiplier = mult1;
            twoStarMultiplier = mult2;
            threeStarMultiplier = mult3;
        }

        public float GetStarMultiplier(StarTier tier) => tier switch
        {
            StarTier.OneStar => oneStarMultiplier,
            StarTier.TwoStar => twoStarMultiplier,
            StarTier.ThreeStar => threeStarMultiplier,
            _ => oneStarMultiplier
        };

        public int GetGoldForStar(StarTier tier)
        {
            return Mathf.RoundToInt(baseGold * GetStarMultiplier(tier));
        }
    }
}
