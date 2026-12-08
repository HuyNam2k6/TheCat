using He.Core.Events;
using UnityEngine;

namespace Ottershi.Core
{
    public static class ColorSushiPalette
    {
        public static readonly Color DarkTeal = new(0.000f, 0.420f, 0.482f, 1f);      // #006B7B
        public static readonly Color SlateGray = new(0.353f, 0.396f, 0.420f, 1f);     // #5A656B
        public static readonly Color WarmTaupe = new(0.804f, 0.796f, 0.745f, 1f);     // #CDCBBE
        public static readonly Color BrightTurquoise = new(0.000f, 0.714f, 0.800f, 1f); // #00B6CC
        public static readonly Color PalePeach = new(0.980f, 0.714f, 0.561f, 1f);     // #FAB68F
        public static readonly Color VibrantOrange = new(0.941f, 0.416f, 0.149f, 1f); // #F06A26
        public static readonly Color DeepMaroon = new(0.459f, 0.137f, 0.090f, 1f);    // #752317
    }

    public enum DishType
    {
        SalmonNigiri = 0,
        TunaNigiri = 1,
        EbiNigiri = 2,
        UnagiNigiri = 3,
        TamagoNigiri = 4,
        AvocadoMaki = 5,
        SalmonAvocadoRoll = 6,
        SesameCaliforniaRoll = 7,
        TobikoRoll = 8,
        IkuraGunkan = 9,
        GoldenSushi = 10
    }

    public enum StarTier
    {
        OneStar = 1,
        TwoStar = 2,
        ThreeStar = 3
    }

    public enum DefectCategory
    {
        None = 0,
        A = 1, // Ingredient
        B = 2, // Preparation
        C = 3, // Presentation
        D = 4, // Hazard / Foreign Object (Lv18+)
        E = 5  // Bomb / Boss Trap (8s countdown)
    }

    public enum DefectClass
    {
        None = 0,
        C1 = 1,
        C2 = 2,
        C3 = 3
    }

    public enum BoosterType
    {
        Magnifier = 0,
        ReverseBelt = 1,
        Freeze = 2,
        OtterChef = 3
    }

    public enum BoosterBundleType
    {
        StarterPack = 0,
        SurvivalBundle = 1
    }

    public enum LanePattern
    {
        Straight = 0,
        Stutter = 1,
        Zigzag = 2,
        LaneShift = 3,
        Crossover = 4,
        Fog = 5
    }

    public enum OttyExpression
    {
        Neutral = 0,
        Happy = 1,
        Excited = 2,
        Surprised = 3,
        Sweating = 4,
        Crying = 5
    }

    public enum OttySkinId
    {
        DefaultChef = 0,
        Banana = 1,
        RainbowUnicorn = 2,
        GrayUnicorn = 3,
        PastryChef = 4
    }

    public enum LevelPhase
    {
        IntroCutscene = 0,
        Playing = 1,
        Frenzy = 2,
        Paused = 3,
        Result = 4
    }

    public enum PlateOutcome
    {
        ServedCorrect = 0,
        ServedWrongOrder = 1,
        ServedDefect = 2,
        ServedHazard = 3,
        TrashedDefect = 4,
        TrashedBomb = 5,
        TrashedGoodPlate = 6,
        SwipeMiss = 7,
        BombExploded = 8,
        ExpiredOffBelt = 9
    }

    public enum BossId
    {
        None = 0,
        Mei = 1,
        Ryu = 2,
        Vulpes = 3
    }

    public enum BossActionType
    {
        None = 0,
        MeiThrowTrap = 1,
        MeiSpeedSurge = 2,
        RyuRandomLaneSurge = 3,
        VulpesPhaseChanged = 4,
        VulpesSpeedBurst = 5,
        VulpesLaneReversal = 6,
        VulpesFinalChaos = 7
    }

    public enum BinVisualState
    {
        Closed = 0,
        Open = 1,
        OpenHover = 2,
        Full = 3
    }

    [System.Serializable]
    public struct OrderItemSpec
    {
        public DishType dish;
        public StarTier starTier;

        public OrderItemSpec(DishType dish, StarTier starTier)
        {
            this.dish = dish;
            this.starTier = starTier;
        }
    }

    public struct LevelRuntimeConfig
    {
        public int LevelNumber;
        public int LaneCount;
        public bool Lane0Forward;
        public bool Lane1Forward;
        public bool Lane2Forward;
        public float BaseSecondsPerPlate;
        public LanePattern PrimaryPattern;
        public bool HasStutter;
        public bool HasZigzag;
        public bool HasLaneShift;
        public bool HasCrossover;
        public bool HasFog;
        public bool HasVariableSpeed;
        public float[] SpeedCycleSeconds;
        public float SpeedCycleStepDuration;
        public float AutoReverseIntervalSeconds;
        public int TargetOrders;
        public int TargetGold;
        public float RequiredAccuracyPercent;
        public float DefectRatio;
        public float C2Weight;
        public float C3Weight;
        public float HazardWeight;
        public float BombWeight;
        public BossId Boss;
        public bool IsDoubleOrder;
        public bool IsRandomOrder;
        public bool AllowTwoStar;
        public bool AllowThreeStar;
        public bool IsFinalLevel30;
    }

    public interface IDishCatalog
    {
        bool TryGetDishVisuals(DishType dish, out Sprite goodSprite, out Sprite defectSprite, out int baseGold);
        Sprite GetPlateSprite();
    }

    public interface IOrderDropTarget
    {
        bool TryAcceptPlate(
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            int laneIndex,
            bool usedCrossoverOrShift,
            bool isBossSpawned);
    }

    public interface ITrashBinTarget
    {
        void SetVisualState(BinVisualState state);
        bool TryTrashPlate(
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            bool isBomb,
            int laneIndex,
            bool isBossSpawned);
    }

    public interface IGameController
    {
        LevelPhase CurrentPhase { get; }
        int CurrentLevelNumber { get; }
        void StartLevel(int levelNumber);
        void PauseGame();
        void ResumeGame();
        void CompleteIntroCutscene();
        void ReturnToLevelSelect();
    }

    public interface IConveyorController
    {
        bool HasStressCondition { get; }
        void ConfigureLevel(in LevelRuntimeConfig config);
        void SpawnBossTrap(int laneIndex, DishType dish, DefectCategory defect, DefectClass defectClass, bool isBomb);
        void SetBossLaneSurge(int laneIndex, float secondsPerPlate, float duration);
        void TriggerLaneReversal(int laneIndex, float warningSeconds);
        Vector3 EvaluateLaneWorldPosition(int laneIndex, float normalizedProgress);
        void ClearAllPlates();
    }

    public interface IBoosterRuntime
    {
        int GetStock(BoosterType type);
        float GetCooldownRemaining(BoosterType type);
        float GetCooldownDuration(BoosterType type);
        bool TryActivate(BoosterType type);
    }

    public interface IScoreHygieneProvider
    {
        int CurrentGold { get; }
        int CurrentScore { get; }
        int CurrentHygiene { get; }
        int MaxHygiene { get; }
        int CurrentCombo { get; }
        float CurrentAccuracyPercent { get; }
        int CompletedOrders { get; }
        int TargetOrders { get; }
    }

    public readonly struct PlateEvaluatedEvent : IEvent
    {
        public readonly PlateOutcome Outcome;
        public readonly DishType Dish;
        public readonly StarTier StarTier;
        public readonly DefectCategory DefectCategory;
        public readonly DefectClass DefectClass;
        public readonly int GoldDelta;
        public readonly int HygieneDelta;
        public readonly int LaneIndex;
        public readonly bool IsAccurateDecision;
        public readonly bool BreaksCombo;
        public readonly bool UsedCrossoverOrShift;
        public readonly bool IsBossSpawned;

        public PlateEvaluatedEvent(
            PlateOutcome outcome,
            DishType dish,
            StarTier starTier,
            DefectCategory defectCategory,
            DefectClass defectClass,
            int goldDelta,
            int hygieneDelta,
            int laneIndex,
            bool isAccurateDecision,
            bool breaksCombo,
            bool usedCrossoverOrShift = false,
            bool isBossSpawned = false)
        {
            Outcome = outcome;
            Dish = dish;
            StarTier = starTier;
            DefectCategory = defectCategory;
            DefectClass = defectClass;
            GoldDelta = goldDelta;
            HygieneDelta = hygieneDelta;
            LaneIndex = laneIndex;
            IsAccurateDecision = isAccurateDecision;
            BreaksCombo = breaksCombo;
            UsedCrossoverOrShift = usedCrossoverOrShift;
            IsBossSpawned = isBossSpawned;
        }
    }

    public readonly struct SwipeMissEvent : IEvent
    {
        public readonly int HygienePenalty;
        public readonly DishType Dish;
        public readonly bool WasDefect;
        public readonly bool WasBomb;

        public SwipeMissEvent(int hygienePenalty, DishType dish, bool wasDefect, bool wasBomb)
        {
            HygienePenalty = hygienePenalty;
            Dish = dish;
            WasDefect = wasDefect;
            WasBomb = wasBomb;
        }
    }

    public readonly struct BombExplodedEvent : IEvent
    {
        public readonly int LaneIndex;
        public readonly int GoldPenalty;
        public readonly int HygienePenalty;

        public BombExplodedEvent(int laneIndex, int goldPenalty, int hygienePenalty)
        {
            LaneIndex = laneIndex;
            GoldPenalty = goldPenalty;
            HygienePenalty = hygienePenalty;
        }
    }

    public readonly struct OrderCompletedEvent : IEvent
    {
        public readonly int OrderIndex;
        public readonly int ItemCount;
        public readonly StarTier HighestStar;
        public readonly int GoldReward;
        public readonly int CrabCoinsReward;
        public readonly bool IsDoubleOrMultiOrder;
        public readonly bool UsedMergedDish;
        public readonly bool UsedCrossoverDish;
        public readonly bool IncludedGoldenSushi;
        public readonly int LaneMask;

        public OrderCompletedEvent(
            int orderIndex,
            int itemCount,
            StarTier highestStar,
            int goldReward,
            int crabCoinsReward,
            bool isDoubleOrMultiOrder,
            bool usedMergedDish,
            bool usedCrossoverDish,
            bool includedGoldenSushi,
            int laneMask)
        {
            OrderIndex = orderIndex;
            ItemCount = itemCount;
            HighestStar = highestStar;
            GoldReward = goldReward;
            CrabCoinsReward = crabCoinsReward;
            IsDoubleOrMultiOrder = isDoubleOrMultiOrder;
            UsedMergedDish = usedMergedDish;
            UsedCrossoverDish = usedCrossoverDish;
            IncludedGoldenSushi = includedGoldenSushi;
            LaneMask = laneMask;
        }
    }

    public readonly struct ComboChangedEvent : IEvent
    {
        public readonly int ComboCount;
        public readonly float BonusMultiplier;
        public readonly bool IsFrenzyActive;
        public readonly int MilestoneReached;

        public ComboChangedEvent(int comboCount, float bonusMultiplier, bool isFrenzyActive, int milestoneReached)
        {
            ComboCount = comboCount;
            BonusMultiplier = bonusMultiplier;
            IsFrenzyActive = isFrenzyActive;
            MilestoneReached = milestoneReached;
        }
    }

    public readonly struct HygieneChangedEvent : IEvent
    {
        public readonly int CurrentHygiene;
        public readonly int MaxHygiene;
        public readonly int Delta;

        public HygieneChangedEvent(int currentHygiene, int maxHygiene, int delta)
        {
            CurrentHygiene = currentHygiene;
            MaxHygiene = maxHygiene;
            Delta = delta;
        }
    }

    public readonly struct BoosterActivatedEvent : IEvent
    {
        public readonly BoosterType Booster;
        public readonly float DurationSeconds;
        public readonly int RemainingStock;

        public BoosterActivatedEvent(BoosterType booster, float durationSeconds, int remainingStock)
        {
            Booster = booster;
            DurationSeconds = durationSeconds;
            RemainingStock = remainingStock;
        }
    }

    public readonly struct BossActionEvent : IEvent
    {
        public readonly BossId Boss;
        public readonly BossActionType ActionType;
        public readonly int Phase;
        public readonly int TargetLane;
        public readonly float SpeedSecondsPerPlate;
        public readonly float DurationSeconds;

        public BossActionEvent(
            BossId boss,
            BossActionType actionType,
            int phase,
            int targetLane,
            float speedSecondsPerPlate,
            float durationSeconds)
        {
            Boss = boss;
            ActionType = actionType;
            Phase = phase;
            TargetLane = targetLane;
            SpeedSecondsPerPlate = speedSecondsPerPlate;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct LevelEndedEvent : IEvent
    {
        public readonly int LevelNumber;
        public readonly bool Passed;
        public readonly int StarsEarned;
        public readonly int FinalScore;
        public readonly float AccuracyPercent;
        public readonly int FinalHygiene;
        public readonly int CrabCoinsEarned;

        public LevelEndedEvent(
            int levelNumber,
            bool passed,
            int starsEarned,
            int finalScore,
            float accuracyPercent,
            int finalHygiene,
            int crabCoinsEarned)
        {
            LevelNumber = levelNumber;
            Passed = passed;
            StarsEarned = starsEarned;
            FinalScore = finalScore;
            AccuracyPercent = accuracyPercent;
            FinalHygiene = finalHygiene;
            CrabCoinsEarned = crabCoinsEarned;
        }
    }

    public readonly struct LevelPhaseChangedEvent : IEvent
    {
        public readonly LevelPhase Previous;
        public readonly LevelPhase Current;
        public readonly int LevelNumber;

        public LevelPhaseChangedEvent(LevelPhase previous, LevelPhase current, int levelNumber)
        {
            Previous = previous;
            Current = current;
            LevelNumber = levelNumber;
        }
    }

    public readonly struct LevelStartedEvent : IEvent
    {
        public readonly int LevelNumber;
        public readonly BossId Boss;
        public readonly int LaneCount;
        public readonly int TargetOrders;
        public readonly int TargetGold;
        public readonly float RequiredAccuracyPercent;

        public LevelStartedEvent(
            int levelNumber,
            BossId boss,
            int laneCount,
            int targetOrders,
            int targetGold,
            float requiredAccuracyPercent)
        {
            LevelNumber = levelNumber;
            Boss = boss;
            LaneCount = laneCount;
            TargetOrders = targetOrders;
            TargetGold = targetGold;
            RequiredAccuracyPercent = requiredAccuracyPercent;
        }
    }

    public readonly struct LaneDirectionWarningEvent : IEvent
    {
        public readonly int LaneIndex;
        public readonly bool NextForward;
        public readonly float WarningSeconds;

        public LaneDirectionWarningEvent(int laneIndex, bool nextForward, float warningSeconds)
        {
            LaneIndex = laneIndex;
            NextForward = nextForward;
            WarningSeconds = warningSeconds;
        }
    }

    public readonly struct OttySkinChangedEvent : IEvent
    {
        public readonly OttySkinId SkinId;
        public OttySkinChangedEvent(OttySkinId skinId) => SkinId = skinId;
    }

    public readonly struct OttyExpressionChangedEvent : IEvent
    {
        public readonly OttyExpression Expression;
        public OttyExpressionChangedEvent(OttyExpression expression) => Expression = expression;
    }

    public readonly struct CurrencyChangedEvent : IEvent
    {
        public readonly int Gold;
        public readonly int CrabCoins;

        public CurrencyChangedEvent(int gold, int crabCoins)
        {
            Gold = gold;
            CrabCoins = crabCoins;
        }
    }

    public readonly struct TutorialHintEvent : IEvent
    {
        public readonly string Title;
        public readonly string Message;

        public TutorialHintEvent(string title, string message)
        {
            Title = title;
            Message = message;
        }
    }
}
