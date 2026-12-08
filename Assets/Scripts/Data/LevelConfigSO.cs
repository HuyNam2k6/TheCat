using System;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Ottershi/Data/Level Config")]
    public class LevelConfigSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private string levelTitle;
        [TextArea(2, 3)]
        [SerializeField] private string tutorialHint;

        [Header("Conveyor Layout")]
        [SerializeField] private int laneCount = 1;
        [SerializeField] private bool lane0Forward = true;
        [SerializeField] private bool lane1Forward = true;
        [SerializeField] private bool lane2Forward = true;
        [SerializeField] private float baseSecondsPerPlate = 3.0f;

        [Header("Patterns & Modifiers")]
        [SerializeField] private LanePattern primaryPattern = LanePattern.Straight;
        [SerializeField] private bool hasStutter;
        [SerializeField] private bool hasZigzag;
        [SerializeField] private bool hasLaneShift;
        [SerializeField] private bool hasCrossover;
        [SerializeField] private bool hasFog;
        [SerializeField] private bool hasVariableSpeed;
        [SerializeField] private float[] speedCycleSeconds = Array.Empty<float>();
        [SerializeField] private float speedCycleStepDuration = 8f;
        [SerializeField] private float autoReverseIntervalSeconds;

        [Header("Targets & Accuracy Gate")]
        [SerializeField] private int targetOrders;
        [SerializeField] private int targetGold = 500;
        [SerializeField] private float requiredAccuracyPercent = 90f;

        [Header("Defect & Hazard Weights")]
        [Range(0f, 1f)] [SerializeField] private float defectRatio = 0.25f;
        [Range(0f, 1f)] [SerializeField] private float c2Weight;
        [Range(0f, 1f)] [SerializeField] private float c3Weight;
        [Range(0f, 1f)] [SerializeField] private float hazardWeight;
        [Range(0f, 1f)] [SerializeField] private float bombWeight;

        [Header("Boss & Order Rules")]
        [SerializeField] private BossId boss = BossId.None;
        [SerializeField] private bool isDoubleOrder;
        [SerializeField] private bool isRandomOrder;
        [SerializeField] private bool allowTwoStar;
        [SerializeField] private bool allowThreeStar;
        [SerializeField] private bool isFinalLevel30;

        [Header("3-Star Quests")]
        [SerializeField] private string star1QuestDescription;
        [SerializeField] private string star2QuestDescription;
        [SerializeField] private string star3QuestDescription;

        public int LevelNumber => levelNumber;
        public string LevelTitle => levelTitle;
        public string TutorialHint => tutorialHint;
        public int LaneCount => laneCount;
        public bool Lane0Forward => lane0Forward;
        public bool Lane1Forward => lane1Forward;
        public bool Lane2Forward => lane2Forward;
        public float BaseSecondsPerPlate => baseSecondsPerPlate;
        public LanePattern PrimaryPattern => primaryPattern;
        public bool HasStutter => hasStutter;
        public bool HasZigzag => hasZigzag;
        public bool HasLaneShift => hasLaneShift;
        public bool HasCrossover => hasCrossover;
        public bool HasFog => hasFog;
        public bool HasVariableSpeed => hasVariableSpeed;
        public float[] SpeedCycleSeconds => speedCycleSeconds;
        public float SpeedCycleStepDuration => speedCycleStepDuration;
        public float AutoReverseIntervalSeconds => autoReverseIntervalSeconds;
        public int TargetOrders => targetOrders;
        public int TargetGold => targetGold;
        public float RequiredAccuracyPercent => requiredAccuracyPercent;
        public float DefectRatio => defectRatio;
        public float C2Weight => c2Weight;
        public float C3Weight => c3Weight;
        public float HazardWeight => hazardWeight;
        public float BombWeight => bombWeight;
        public BossId Boss => boss;
        public bool IsDoubleOrder => isDoubleOrder;
        public bool IsRandomOrder => isRandomOrder;
        public bool AllowTwoStar => allowTwoStar;
        public bool AllowThreeStar => allowThreeStar;
        public bool IsFinalLevel30 => isFinalLevel30;
        public string Star1QuestDescription => star1QuestDescription;
        public string Star2QuestDescription => star2QuestDescription;
        public string Star3QuestDescription => star3QuestDescription;

        public void Configure(
            int number,
            string title,
            int lanes,
            bool l0Fwd,
            bool l1Fwd,
            bool l2Fwd,
            float baseSec,
            LanePattern pattern,
            bool stutter,
            bool zigzag,
            bool laneShift,
            bool crossover,
            bool fog,
            bool variableSpeed,
            float[] cycleSeconds,
            float cycleStepDuration,
            float autoReverseSec,
            int ordersTarget,
            int goldTarget,
            float minAccuracy,
            float defRatio,
            float c2,
            float c3,
            float hazard,
            float bomb,
            BossId bossId,
            bool doubleOrder,
            bool randomOrder,
            bool twoStar,
            bool threeStar,
            bool final30,
            string star1Desc,
            string star2Desc,
            string star3Desc,
            string hint = "")
        {
            levelNumber = number;
            levelTitle = title;
            tutorialHint = hint;
            laneCount = lanes;
            lane0Forward = l0Fwd;
            lane1Forward = l1Fwd;
            lane2Forward = l2Fwd;
            baseSecondsPerPlate = baseSec;
            primaryPattern = pattern;
            hasStutter = stutter;
            hasZigzag = zigzag;
            hasLaneShift = laneShift;
            hasCrossover = crossover;
            hasFog = fog;
            hasVariableSpeed = variableSpeed;
            speedCycleSeconds = cycleSeconds ?? Array.Empty<float>();
            speedCycleStepDuration = cycleStepDuration;
            autoReverseIntervalSeconds = autoReverseSec;
            targetOrders = ordersTarget;
            targetGold = goldTarget;
            requiredAccuracyPercent = minAccuracy;
            defectRatio = defRatio;
            c2Weight = c2;
            c3Weight = c3;
            hazardWeight = hazard;
            bombWeight = bomb;
            boss = bossId;
            isDoubleOrder = doubleOrder;
            isRandomOrder = randomOrder;
            allowTwoStar = twoStar;
            allowThreeStar = threeStar;
            isFinalLevel30 = final30;
            star1QuestDescription = star1Desc;
            star2QuestDescription = star2Desc;
            star3QuestDescription = star3Desc;
        }

        public LevelRuntimeConfig ToRuntimeConfig()
        {
            return new LevelRuntimeConfig
            {
                LevelNumber = levelNumber,
                LaneCount = laneCount,
                Lane0Forward = lane0Forward,
                Lane1Forward = lane1Forward,
                Lane2Forward = lane2Forward,
                BaseSecondsPerPlate = baseSecondsPerPlate,
                PrimaryPattern = primaryPattern,
                HasStutter = hasStutter,
                HasZigzag = hasZigzag,
                HasLaneShift = hasLaneShift,
                HasCrossover = hasCrossover,
                HasFog = hasFog,
                HasVariableSpeed = hasVariableSpeed,
                SpeedCycleSeconds = speedCycleSeconds ?? Array.Empty<float>(),
                SpeedCycleStepDuration = speedCycleStepDuration,
                AutoReverseIntervalSeconds = autoReverseIntervalSeconds,
                TargetOrders = targetOrders,
                TargetGold = targetGold,
                RequiredAccuracyPercent = requiredAccuracyPercent,
                DefectRatio = defectRatio,
                C2Weight = c2Weight,
                C3Weight = c3Weight,
                HazardWeight = hazardWeight,
                BombWeight = bombWeight,
                Boss = boss,
                IsDoubleOrder = isDoubleOrder,
                IsRandomOrder = isRandomOrder,
                AllowTwoStar = allowTwoStar,
                AllowThreeStar = allowThreeStar,
                IsFinalLevel30 = isFinalLevel30
            };
        }
    }
}
