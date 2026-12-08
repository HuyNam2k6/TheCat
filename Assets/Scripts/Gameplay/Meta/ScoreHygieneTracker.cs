using System;
using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Meta
{
    public readonly struct LevelProgressSnapshot
    {
        public readonly int LevelNumber;
        public readonly int Gold;
        public readonly int Score;
        public readonly int Hygiene;
        public readonly int MaxHygiene;
        public readonly int Combo;
        public readonly float AccuracyPercent;
        public readonly int CompletedOrders;
        public readonly int TargetOrders;
        public readonly int TargetGold;
        public readonly float RequiredAccuracyPercent;
        public readonly int TrashedDefects;
        public readonly int TrashedC3Count;
        public readonly int TrashedBossTraps;
        public readonly int TotalBossTrapsSpawned;
        public readonly int MissedDefects;
        public readonly int MissedC3Count;
        public readonly int SwipeMissCount;
        public readonly int BombExplosionCount;
        public readonly int BombsDefusedCount;
        public readonly int MaxComboReached;
        public readonly int DistinctLanesServedMask;
        public readonly int CrossoverOrdersCompleted;
        public readonly int ThreeStarOrdersCompleted;
        public readonly int MaxConsecutiveDoubleOrders;
        public readonly int UsedBoostersMask;
        public readonly bool ServedGoldenSushi;
        public readonly int TrashedDuringMagnifier;
        public readonly bool CompletedOrderDuringFreeze;
        public readonly bool UsedFreezeAtHighSpeed;
        public readonly int CrabCoinsEarned;

        public LevelProgressSnapshot(
            int levelNumber,
            int gold,
            int score,
            int hygiene,
            int maxHygiene,
            int combo,
            float accuracyPercent,
            int completedOrders,
            int targetOrders,
            int targetGold,
            float requiredAccuracyPercent,
            int trashedDefects,
            int trashedC3Count,
            int trashedBossTraps,
            int totalBossTrapsSpawned,
            int missedDefects,
            int missedC3Count,
            int swipeMissCount,
            int bombExplosionCount,
            int bombsDefusedCount,
            int maxComboReached,
            int distinctLanesServedMask,
            int crossoverOrdersCompleted,
            int threeStarOrdersCompleted,
            int maxConsecutiveDoubleOrders,
            int usedBoostersMask,
            bool servedGoldenSushi,
            int trashedDuringMagnifier,
            bool completedOrderDuringFreeze,
            bool usedFreezeAtHighSpeed,
            int crabCoinsEarned)
        {
            LevelNumber = levelNumber;
            Gold = gold;
            Score = score;
            Hygiene = hygiene;
            MaxHygiene = maxHygiene;
            Combo = combo;
            AccuracyPercent = accuracyPercent;
            CompletedOrders = completedOrders;
            TargetOrders = targetOrders;
            TargetGold = targetGold;
            RequiredAccuracyPercent = requiredAccuracyPercent;
            TrashedDefects = trashedDefects;
            TrashedC3Count = trashedC3Count;
            TrashedBossTraps = trashedBossTraps;
            TotalBossTrapsSpawned = totalBossTrapsSpawned;
            MissedDefects = missedDefects;
            MissedC3Count = missedC3Count;
            SwipeMissCount = swipeMissCount;
            BombExplosionCount = bombExplosionCount;
            BombsDefusedCount = bombsDefusedCount;
            MaxComboReached = maxComboReached;
            DistinctLanesServedMask = distinctLanesServedMask;
            CrossoverOrdersCompleted = crossoverOrdersCompleted;
            ThreeStarOrdersCompleted = threeStarOrdersCompleted;
            MaxConsecutiveDoubleOrders = maxConsecutiveDoubleOrders;
            UsedBoostersMask = usedBoostersMask;
            ServedGoldenSushi = servedGoldenSushi;
            TrashedDuringMagnifier = trashedDuringMagnifier;
            CompletedOrderDuringFreeze = completedOrderDuringFreeze;
            UsedFreezeAtHighSpeed = usedFreezeAtHighSpeed;
            CrabCoinsEarned = crabCoinsEarned;
        }
    }

    public readonly struct ScoreHygieneDeltaResult
    {
        public readonly bool ComboChanged;
        public readonly ComboChangedEvent ComboEvent;
        public readonly bool HygieneChanged;
        public readonly HygieneChangedEvent HygieneEvent;
        public readonly bool ShouldEndLevel;

        public ScoreHygieneDeltaResult(
            bool comboChanged,
            ComboChangedEvent comboEvent,
            bool hygieneChanged,
            HygieneChangedEvent hygieneEvent,
            bool shouldEndLevel)
        {
            ComboChanged = comboChanged;
            ComboEvent = comboEvent;
            HygieneChanged = hygieneChanged;
            HygieneEvent = hygieneEvent;
            ShouldEndLevel = shouldEndLevel;
        }
    }

    /// <summary>
    /// Pure C# scoring, combo, hygiene, accuracy, and 30-level 3-star evaluation model.
    /// </summary>
    public sealed class ScoreHygieneModel
    {
        public const int DefaultMaxHygiene = 500;
        public const int SwipeMissHygienePenalty = 50;
        public const int BombExplodedHygienePenalty = 50;
        public const int BombExplodedGoldPenalty = 200;
        public const int ServedHazardHygienePenalty = 100;
        public const int ServedHazardGoldPenalty = 300;
        public const int ServedDefectHygienePenalty = 50;
        public const int ServedDefectGoldPenalty = 100;
        public const int TrashedGoodPlateHygienePenalty = 25;
        public const int AccurateServeHygieneRestore = 10;
        public const int AccurateTrashHygieneRestore = 5;

        public int LevelNumber { get; private set; } = 1;
        public int CurrentGold { get; private set; }
        public int CurrentScore { get; private set; }
        public int CurrentHygiene { get; private set; }
        public int MaxHygiene { get; private set; }
        public int CurrentCombo { get; private set; }
        public float ComboBonusMultiplier { get; private set; } = 1f;
        public bool IsFrenzyActive { get; private set; }
        public int AccurateDecisions { get; private set; }
        public int TotalDecisions { get; private set; }
        public int CompletedOrders { get; private set; }
        public int TargetOrders { get; private set; }
        public int TargetGold { get; private set; }
        public float RequiredAccuracyPercent { get; private set; } = 90f;
        public bool IsLevelEnded { get; private set; }

        public int TrashedDefects { get; private set; }
        public int TrashedC3Count { get; private set; }
        public int TrashedBossTraps { get; private set; }
        public int TotalBossTrapsSpawned { get; private set; }
        public int MissedDefects { get; private set; }
        public int MissedC3Count { get; private set; }
        public int SwipeMissCount { get; private set; }
        public int BombExplosionCount { get; private set; }
        public int BombsDefusedCount { get; private set; }
        public int MaxComboReached { get; private set; }
        public int DistinctLanesServedMask { get; private set; }
        public int CrossoverOrdersCompleted { get; private set; }
        public int ThreeStarOrdersCompleted { get; private set; }
        public int ConsecutiveDoubleOrders { get; private set; }
        public int MaxConsecutiveDoubleOrders { get; private set; }
        public int UsedBoostersMask { get; private set; }
        public bool ServedGoldenSushi { get; private set; }
        public int TrashedDuringMagnifier { get; private set; }
        public bool CompletedOrderDuringFreeze { get; private set; }
        public bool UsedFreezeAtHighSpeed { get; private set; }
        public int CrabCoinsEarned { get; private set; }
        public bool MagnifierActive { get; private set; }
        public bool FreezeActive { get; private set; }
        public int GoodPlatesServed { get; private set; }

        public float CurrentAccuracyPercent =>
            TotalDecisions <= 0 ? 100f : (AccurateDecisions / (float)TotalDecisions) * 100f;

        public ScoreHygieneModel(int maxHygiene = DefaultMaxHygiene)
        {
            MaxHygiene = Math.Max(1, maxHygiene);
            CurrentHygiene = MaxHygiene;
        }

        public void ResetForLevel(
            int levelNumber,
            int targetOrders,
            int targetGold,
            float requiredAccuracyPercent = -1f,
            int maxHygiene = DefaultMaxHygiene)
        {
            LevelNumber = Math.Clamp(levelNumber, 1, 30);
            TargetOrders = Math.Max(0, targetOrders);
            TargetGold = Math.Max(0, targetGold);
            float stageGate = GetDefaultRequiredAccuracyPercent(LevelNumber);
            RequiredAccuracyPercent = requiredAccuracyPercent > 0f
                ? Math.Max(requiredAccuracyPercent, 0f)
                : stageGate;

            MaxHygiene = Math.Max(1, maxHygiene);
            CurrentHygiene = MaxHygiene;
            CurrentGold = 0;
            CurrentScore = 0;
            CurrentCombo = 0;
            ComboBonusMultiplier = 1f;
            IsFrenzyActive = false;
            AccurateDecisions = 0;
            TotalDecisions = 0;
            CompletedOrders = 0;
            IsLevelEnded = false;

            TrashedDefects = 0;
            TrashedC3Count = 0;
            TrashedBossTraps = 0;
            TotalBossTrapsSpawned = 0;
            MissedDefects = 0;
            MissedC3Count = 0;
            SwipeMissCount = 0;
            BombExplosionCount = 0;
            BombsDefusedCount = 0;
            MaxComboReached = 0;
            DistinctLanesServedMask = 0;
            CrossoverOrdersCompleted = 0;
            ThreeStarOrdersCompleted = 0;
            ConsecutiveDoubleOrders = 0;
            MaxConsecutiveDoubleOrders = 0;
            UsedBoostersMask = 0;
            ServedGoldenSushi = false;
            TrashedDuringMagnifier = 0;
            CompletedOrderDuringFreeze = false;
            UsedFreezeAtHighSpeed = false;
            CrabCoinsEarned = 0;
            MagnifierActive = false;
            FreezeActive = false;
            GoodPlatesServed = 0;
        }

        public void SetBoosterWindowState(bool magnifierActive, bool freezeActive)
        {
            MagnifierActive = magnifierActive;
            FreezeActive = freezeActive;
        }

        public void RecordBoosterUsed(BoosterType booster, bool isHighSpeedNow = false)
        {
            UsedBoostersMask |= 1 << (int)booster;
            if (booster == BoosterType.Magnifier)
            {
                MagnifierActive = true;
            }
            else if (booster == BoosterType.Freeze)
            {
                FreezeActive = true;
                if (isHighSpeedNow)
                {
                    UsedFreezeAtHighSpeed = true;
                }
            }
        }

        public void RecordBossTrapSpawned()
        {
            TotalBossTrapsSpawned++;
        }

        public ScoreHygieneDeltaResult RecordSwipeMiss(
            DishType dish = DishType.SalmonNigiri,
            bool wasDefect = false,
            bool wasBomb = false,
            int hygienePenalty = SwipeMissHygienePenalty)
        {
            return RecordPlateEvaluated(new PlateEvaluatedEvent(
                outcome: PlateOutcome.SwipeMiss,
                dish: dish,
                starTier: StarTier.OneStar,
                defectCategory: wasBomb ? DefectCategory.E : (wasDefect ? DefectCategory.A : DefectCategory.None),
                defectClass: DefectClass.None,
                goldDelta: 0,
                hygieneDelta: -Math.Abs(hygienePenalty),
                laneIndex: 0,
                isAccurateDecision: false,
                breaksCombo: true));
        }

        public ScoreHygieneDeltaResult RecordBombExploded(
            int laneIndex = 0,
            int goldPenalty = BombExplodedGoldPenalty,
            int hygienePenalty = BombExplodedHygienePenalty)
        {
            return RecordPlateEvaluated(new PlateEvaluatedEvent(
                outcome: PlateOutcome.BombExploded,
                dish: DishType.SalmonNigiri,
                starTier: StarTier.OneStar,
                defectCategory: DefectCategory.E,
                defectClass: DefectClass.None,
                goldDelta: -Math.Abs(goldPenalty),
                hygieneDelta: -Math.Abs(hygienePenalty),
                laneIndex: laneIndex,
                isAccurateDecision: false,
                breaksCombo: true));
        }

        public ScoreHygieneDeltaResult RecordPlateEvaluated(in PlateEvaluatedEvent evt)
        {
            if (IsLevelEnded)
            {
                return default;
            }

            TotalDecisions++;
            if (evt.IsAccurateDecision)
            {
                AccurateDecisions++;
            }

            int goldDelta = ResolveGoldDelta(evt);
            if (goldDelta > 0)
            {
                int boostedGold = Mathf.RoundToInt(goldDelta * ComboBonusMultiplier);
                CurrentGold += boostedGold;
                CurrentScore += boostedGold;
            }
            else if (goldDelta < 0)
            {
                CurrentGold = Math.Max(0, CurrentGold + goldDelta);
                CurrentScore = Math.Max(0, CurrentScore + goldDelta);
            }

            int hygieneDelta = ResolveHygieneDelta(evt);
            int previousHygiene = CurrentHygiene;
            CurrentHygiene = Math.Clamp(CurrentHygiene + hygieneDelta, 0, MaxHygiene);
            int actualHygieneDelta = CurrentHygiene - previousHygiene;
            bool hygieneChanged = actualHygieneDelta != 0 || hygieneDelta != 0;

            TrackDecisionTelemetry(evt);

            bool comboChanged = false;
            ComboChangedEvent comboEvent = default;
            if (evt.BreaksCombo)
            {
                if (CurrentCombo != 0)
                {
                    CurrentCombo = 0;
                    ComboBonusMultiplier = 1f;
                    IsFrenzyActive = false;
                    comboChanged = true;
                    comboEvent = new ComboChangedEvent(0, ComboBonusMultiplier, false, 0);
                }

                if (evt.Outcome == PlateOutcome.ServedWrongOrder ||
                    evt.Outcome == PlateOutcome.ServedDefect ||
                    evt.Outcome == PlateOutcome.ServedHazard)
                {
                    ConsecutiveDoubleOrders = 0;
                }
            }
            else if (evt.IsAccurateDecision)
            {
                int prevCombo = CurrentCombo;
                CurrentCombo++;
                if (CurrentCombo > MaxComboReached)
                {
                    MaxComboReached = CurrentCombo;
                }

                int milestoneReached = GetCrossedMilestone(prevCombo, CurrentCombo);
                ComboBonusMultiplier = GetBonusMultiplierForCombo(CurrentCombo);
                IsFrenzyActive = CurrentCombo >= 30;
                comboChanged = true;
                comboEvent = new ComboChangedEvent(CurrentCombo, ComboBonusMultiplier, IsFrenzyActive, milestoneReached);
            }

            bool shouldEnd = CheckGoalOrFailReached();
            return new ScoreHygieneDeltaResult(
                comboChanged,
                comboEvent,
                hygieneChanged,
                new HygieneChangedEvent(CurrentHygiene, MaxHygiene, actualHygieneDelta),
                shouldEnd);
        }

        public bool RecordOrderCompleted(in OrderCompletedEvent evt)
        {
            if (IsLevelEnded)
            {
                return false;
            }

            CompletedOrders++;
            int boostedOrderGold = Mathf.RoundToInt(evt.GoldReward * ComboBonusMultiplier);
            CurrentGold += boostedOrderGold;
            CurrentScore += boostedOrderGold + 100 * evt.ItemCount;
            CrabCoinsEarned += Math.Max(0, evt.CrabCoinsReward);

            DistinctLanesServedMask |= evt.LaneMask;
            if (evt.UsedCrossoverDish)
            {
                CrossoverOrdersCompleted++;
            }

            if (evt.HighestStar == StarTier.ThreeStar)
            {
                ThreeStarOrdersCompleted++;
            }

            if (evt.IncludedGoldenSushi)
            {
                ServedGoldenSushi = true;
            }

            if (FreezeActive)
            {
                CompletedOrderDuringFreeze = true;
            }

            if (evt.IsDoubleOrMultiOrder)
            {
                ConsecutiveDoubleOrders++;
                if (ConsecutiveDoubleOrders > MaxConsecutiveDoubleOrders)
                {
                    MaxConsecutiveDoubleOrders = ConsecutiveDoubleOrders;
                }
            }

            return CheckGoalOrFailReached();
        }

        public LevelEndedEvent BuildLevelEndedResult()
        {
            IsLevelEnded = true;
            bool metAccuracy = CurrentAccuracyPercent >= RequiredAccuracyPercent;
            bool metPrimaryGoal = TargetOrders > 0
                ? CompletedOrders >= TargetOrders
                : (TargetGold <= 0 || CurrentGold >= TargetGold);
            bool passed = CurrentHygiene > 0 && metAccuracy && metPrimaryGoal;

            int starsEarned = passed ? EvaluateStars() : 0;
            int totalCrabCoins = passed ? (CrabCoinsEarned + 20 + LevelNumber * 3 + starsEarned * 15) : 0;
            CrabCoinsEarned = totalCrabCoins;

            return new LevelEndedEvent(
                levelNumber: LevelNumber,
                passed: passed,
                starsEarned: starsEarned,
                finalScore: CurrentScore,
                accuracyPercent: CurrentAccuracyPercent,
                finalHygiene: CurrentHygiene,
                crabCoinsEarned: totalCrabCoins);
        }

        public int EvaluateStars()
        {
            bool metAccuracy = CurrentAccuracyPercent >= RequiredAccuracyPercent;
            bool metPrimaryGoal = TargetOrders > 0
                ? CompletedOrders >= TargetOrders
                : (TargetGold <= 0 || CurrentGold >= TargetGold);

            if (CurrentHygiene <= 0 || !metAccuracy || !metPrimaryGoal)
            {
                return 0;
            }

            LevelProgressSnapshot snap = CaptureSnapshot();
            bool star2 = EvaluateStar2(snap);
            bool star3 = EvaluateStar3(snap);

            if (star2 && star3)
            {
                return 3;
            }

            if (star2 || star3)
            {
                return 2;
            }

            return 1;
        }

        public LevelProgressSnapshot CaptureSnapshot()
        {
            return new LevelProgressSnapshot(
                LevelNumber,
                CurrentGold,
                CurrentScore,
                CurrentHygiene,
                MaxHygiene,
                CurrentCombo,
                CurrentAccuracyPercent,
                CompletedOrders,
                TargetOrders,
                TargetGold,
                RequiredAccuracyPercent,
                TrashedDefects,
                TrashedC3Count,
                TrashedBossTraps,
                TotalBossTrapsSpawned,
                MissedDefects,
                MissedC3Count,
                SwipeMissCount,
                BombExplosionCount,
                BombsDefusedCount,
                MaxComboReached,
                DistinctLanesServedMask,
                CrossoverOrdersCompleted,
                ThreeStarOrdersCompleted,
                MaxConsecutiveDoubleOrders,
                UsedBoostersMask,
                ServedGoldenSushi,
                TrashedDuringMagnifier,
                CompletedOrderDuringFreeze,
                UsedFreezeAtHighSpeed,
                CrabCoinsEarned);
        }

        public static float GetDefaultRequiredAccuracyPercent(int levelNumber)
        {
            if (levelNumber <= 3) return 90f;
            if (levelNumber <= 5) return 91f;
            if (levelNumber <= 7) return 92f;
            if (levelNumber <= 10) return 93f;
            if (levelNumber <= 13) return 94f;
            if (levelNumber <= 16) return 95f;
            if (levelNumber <= 20) return 94f;
            if (levelNumber <= 24) return 95f;
            if (levelNumber <= 26) return 95f;
            if (levelNumber <= 28) return 96f;
            if (levelNumber == 29) return 97f;
            return 98f;
        }

        public static float GetBonusMultiplierForCombo(int combo)
        {
            if (combo >= 30) return 1.30f;
            if (combo >= 20) return 1.20f;
            if (combo >= 10) return 1.10f;
            if (combo >= 5) return 1.05f;
            return 1.00f;
        }

        private static int GetCrossedMilestone(int previousCombo, int currentCombo)
        {
            if (previousCombo < 30 && currentCombo >= 30) return 30;
            if (previousCombo < 20 && currentCombo >= 20) return 20;
            if (previousCombo < 10 && currentCombo >= 10) return 10;
            if (previousCombo < 5 && currentCombo >= 5) return 5;
            return 0;
        }

        private bool CheckGoalOrFailReached()
        {
            if (CurrentHygiene <= 0)
            {
                return true;
            }

            if (TargetOrders > 0)
            {
                return CompletedOrders >= TargetOrders;
            }

            return TargetGold > 0 && CurrentGold >= TargetGold;
        }

        private void TrackDecisionTelemetry(in PlateEvaluatedEvent evt)
        {
            switch (evt.Outcome)
            {
                case PlateOutcome.ServedCorrect:
                    GoodPlatesServed++;
                    if (evt.LaneIndex >= 0 && evt.LaneIndex < 31)
                    {
                        DistinctLanesServedMask |= 1 << evt.LaneIndex;
                    }
                    if (evt.Dish == DishType.GoldenSushi)
                    {
                        ServedGoldenSushi = true;
                    }
                    break;

                case PlateOutcome.TrashedDefect:
                    TrashedDefects++;
                    if (evt.DefectClass == DefectClass.C3)
                    {
                        TrashedC3Count++;
                    }
                    if (evt.IsBossSpawned)
                    {
                        TrashedBossTraps++;
                    }
                    if (MagnifierActive)
                    {
                        TrashedDuringMagnifier++;
                    }
                    break;

                case PlateOutcome.TrashedBomb:
                    TrashedDefects++;
                    BombsDefusedCount++;
                    if (evt.IsBossSpawned)
                    {
                        TrashedBossTraps++;
                    }
                    if (MagnifierActive)
                    {
                        TrashedDuringMagnifier++;
                    }
                    break;

                case PlateOutcome.SwipeMiss:
                    SwipeMissCount++;
                    break;

                case PlateOutcome.BombExploded:
                    BombExplosionCount++;
                    break;

                case PlateOutcome.ServedDefect:
                case PlateOutcome.ServedHazard:
                case PlateOutcome.ExpiredOffBelt:
                    if (evt.DefectCategory != DefectCategory.None)
                    {
                        MissedDefects++;
                        if (evt.DefectClass == DefectClass.C3)
                        {
                            MissedC3Count++;
                        }
                    }
                    break;
            }
        }

        private static int ResolveGoldDelta(in PlateEvaluatedEvent evt)
        {
            if (evt.GoldDelta != 0)
            {
                return evt.GoldDelta;
            }

            return evt.Outcome switch
            {
                PlateOutcome.ServedHazard => -ServedHazardGoldPenalty,
                PlateOutcome.BombExploded => -BombExplodedGoldPenalty,
                PlateOutcome.ServedDefect => -ServedDefectGoldPenalty,
                _ => 0
            };
        }

        private static int ResolveHygieneDelta(in PlateEvaluatedEvent evt)
        {
            if (evt.HygieneDelta != 0)
            {
                return evt.HygieneDelta;
            }

            return evt.Outcome switch
            {
                PlateOutcome.SwipeMiss => -SwipeMissHygienePenalty,
                PlateOutcome.BombExploded => -BombExplodedHygienePenalty,
                PlateOutcome.ServedHazard => -ServedHazardHygienePenalty,
                PlateOutcome.ServedDefect => -ServedDefectHygienePenalty,
                PlateOutcome.TrashedGoodPlate => -TrashedGoodPlateHygienePenalty,
                PlateOutcome.ServedCorrect => AccurateServeHygieneRestore,
                PlateOutcome.TrashedDefect => AccurateTrashHygieneRestore,
                PlateOutcome.TrashedBomb => AccurateTrashHygieneRestore,
                _ => 0
            };
        }

        private bool EvaluateStar2(in LevelProgressSnapshot s)
        {
            float hygieneRatio = s.Hygiene / (float)s.MaxHygiene;
            return s.LevelNumber switch
            {
                1 => s.AccuracyPercent > 90f,
                2 => s.SwipeMissCount <= 2,
                3 => GoodPlatesServed >= 15,
                4 => s.TrashedDefects > 15,
                5 => s.CompletedOrders >= 5,
                6 => s.CompletedOrders >= 7,
                7 => s.CompletedOrders >= 7,
                8 => s.CrossoverOrdersCompleted >= 2 || s.CompletedOrders >= s.TargetOrders,
                9 => s.CompletedOrders >= 8,
                10 => (s.UsedBoostersMask & (1 << (int)BoosterType.ReverseBelt)) != 0,
                11 => s.CompletedOrders >= 7,
                12 => s.TrashedDefects >= 12,
                13 => (s.UsedBoostersMask & (1 << (int)BoosterType.Freeze)) != 0,
                14 => (s.UsedBoostersMask & (1 << (int)BoosterType.Magnifier)) != 0,
                15 => (s.UsedBoostersMask & (1 << (int)BoosterType.OtterChef)) != 0,
                16 => s.MaxComboReached >= 5,
                17 => s.TotalBossTrapsSpawned == 0 || s.TrashedBossTraps >= s.TotalBossTrapsSpawned,
                18 => s.TrashedC3Count > 5,
                19 => s.BombsDefusedCount > 3,
                20 => (s.UsedBoostersMask & (1 << (int)BoosterType.Freeze)) != 0,
                21 => s.UsedFreezeAtHighSpeed || (s.UsedBoostersMask & (1 << (int)BoosterType.Freeze)) != 0,
                22 => CountBits(s.DistinctLanesServedMask) >= 3,
                23 => CountBits(s.DistinctLanesServedMask) >= 3,
                24 => s.TrashedC3Count >= 5,
                25 => s.CompletedOrders >= 10,
                26 => s.MaxComboReached >= 8,
                27 => s.CrossoverOrdersCompleted >= 1,
                28 => CountBits(s.UsedBoostersMask) >= 3,
                29 => s.ThreeStarOrdersCompleted >= 3,
                30 => s.ThreeStarOrdersCompleted >= 3,
                _ => hygieneRatio >= 0.90f
            };
        }

        private static bool EvaluateStar3(in LevelProgressSnapshot s)
        {
            float hygieneRatio = s.Hygiene / (float)s.MaxHygiene;
            return s.LevelNumber switch
            {
                1 => s.MissedDefects == 0,
                2 => hygieneRatio >= 0.90f,
                3 => hygieneRatio >= 0.90f,
                4 => s.AccuracyPercent > 94f && s.SwipeMissCount == 0,
                5 => s.CompletedOrders >= 5 && s.AccuracyPercent > 93f,
                6 => s.CompletedOrders >= 7 && s.MissedDefects == 0,
                7 => CountBits(s.DistinctLanesServedMask) >= 2 && s.AccuracyPercent > 93f,
                8 => s.MissedDefects == 0 && s.AccuracyPercent >= s.RequiredAccuracyPercent,
                9 => s.MaxConsecutiveDoubleOrders >= 3,
                10 => (s.UsedBoostersMask & (1 << (int)BoosterType.ReverseBelt)) != 0 && s.AccuracyPercent >= 93f,
                11 => s.AccuracyPercent >= 94f,
                12 => s.AccuracyPercent >= 95f,
                13 => s.CompletedOrderDuringFreeze || ((s.UsedBoostersMask & (1 << (int)BoosterType.Freeze)) != 0 && s.AccuracyPercent >= 94f),
                14 => s.TrashedDuringMagnifier > 5,
                15 => (s.UsedBoostersMask & (1 << (int)BoosterType.OtterChef)) != 0 && s.BombExplosionCount == 0,
                16 => s.AccuracyPercent >= 95f,
                17 => s.AccuracyPercent >= 95f,
                18 => s.MissedC3Count == 0,
                19 => s.BombExplosionCount == 0,
                20 => s.CompletedOrderDuringFreeze && s.MissedDefects == 0,
                21 => s.AccuracyPercent >= 95f,
                22 => s.MissedDefects == 0 && s.SwipeMissCount == 0,
                23 => s.AccuracyPercent >= 96f,
                24 => s.MissedC3Count == 0,
                25 => s.BombExplosionCount == 0 && s.AccuracyPercent >= 96f,
                26 => s.AccuracyPercent >= 96f,
                27 => s.ThreeStarOrdersCompleted >= 3,
                28 => s.BombExplosionCount == 0,
                29 => s.AccuracyPercent >= 97f && s.BombExplosionCount == 0,
                30 => s.AccuracyPercent >= 98f && s.BombExplosionCount == 0 && s.ServedGoldenSushi,
                _ => s.AccuracyPercent >= s.RequiredAccuracyPercent
            };
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                count += mask & 1;
                mask >>= 1;
            }

            return count;
        }
    }

    public sealed class ScoreHygieneTracker : MonoBehaviour, IScoreHygieneProvider, ITrashBinTarget
    {
        [SerializeField] private int m_MaxHygiene = ScoreHygieneModel.DefaultMaxHygiene;

        private readonly ScoreHygieneModel m_Model = new();
        private BinVisualState m_BinVisualState = BinVisualState.Closed;

        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseChangedBinding;
        private EventBinding<PlateEvaluatedEvent> m_PlateEvaluatedBinding;
        private EventBinding<OrderCompletedEvent> m_OrderCompletedBinding;
        private EventBinding<BoosterActivatedEvent> m_BoosterActivatedBinding;
        private EventBinding<BossActionEvent> m_BossActionBinding;

        private float m_MagnifierRemaining;
        private float m_FreezeRemaining;
        private bool m_IsPaused;

        public ScoreHygieneModel Model => m_Model;
        public BinVisualState CurrentBinVisualState => m_BinVisualState;

        public int CurrentGold => m_Model.CurrentGold;
        public int CurrentScore => m_Model.CurrentScore;
        public int CurrentHygiene => m_Model.CurrentHygiene;
        public int MaxHygiene => m_Model.MaxHygiene;
        public int CurrentCombo => m_Model.CurrentCombo;
        public float CurrentAccuracyPercent => m_Model.CurrentAccuracyPercent;
        public int CompletedOrders => m_Model.CompletedOrders;
        public int TargetOrders => m_Model.TargetOrders;

        public event Action<BinVisualState> OnBinVisualStateChanged;

        private void Awake()
        {
            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(HandleLevelStarted);
            m_PhaseChangedBinding = new EventBinding<LevelPhaseChangedEvent>(evt =>
                m_IsPaused = evt.Current != LevelPhase.Playing && evt.Current != LevelPhase.Frenzy);
            m_PlateEvaluatedBinding = new EventBinding<PlateEvaluatedEvent>(HandlePlateEvaluated);
            m_OrderCompletedBinding = new EventBinding<OrderCompletedEvent>(HandleOrderCompleted);
            m_BoosterActivatedBinding = new EventBinding<BoosterActivatedEvent>(HandleBoosterActivated);
            m_BossActionBinding = new EventBinding<BossActionEvent>(HandleBossAction);
        }

        private void OnEnable()
        {
            ServiceLocator.Global.Register<IScoreHygieneProvider>(this, overwrite: true);
            ServiceLocator.Global.Register<ITrashBinTarget>(this, overwrite: true);
            ServiceLocator.Global.Register(this, overwrite: true);

            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseChangedBinding);
            EventBus<PlateEvaluatedEvent>.Register(m_PlateEvaluatedBinding);
            EventBus<OrderCompletedEvent>.Register(m_OrderCompletedBinding);
            EventBus<BoosterActivatedEvent>.Register(m_BoosterActivatedBinding);
            EventBus<BossActionEvent>.Register(m_BossActionBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseChangedBinding);
            EventBus<PlateEvaluatedEvent>.Deregister(m_PlateEvaluatedBinding);
            EventBus<OrderCompletedEvent>.Deregister(m_OrderCompletedBinding);
            EventBus<BoosterActivatedEvent>.Deregister(m_BoosterActivatedBinding);
            EventBus<BossActionEvent>.Deregister(m_BossActionBinding);

            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<IScoreHygieneProvider>();
                ServiceLocator.Global.Unregister<ITrashBinTarget>();
                ServiceLocator.Global.Unregister<ScoreHygieneTracker>();
            }
        }

        private void Update()
        {
            if (m_IsPaused)
            {
                return;
            }

            if (m_MagnifierRemaining > 0f || m_FreezeRemaining > 0f)
            {
                float dt = Time.deltaTime;
                if (m_MagnifierRemaining > 0f)
                {
                    m_MagnifierRemaining = Math.Max(0f, m_MagnifierRemaining - dt);
                }

                if (m_FreezeRemaining > 0f)
                {
                    m_FreezeRemaining = Math.Max(0f, m_FreezeRemaining - dt);
                }

                m_Model.SetBoosterWindowState(m_MagnifierRemaining > 0f, m_FreezeRemaining > 0f);
            }
        }

        public void SetVisualState(BinVisualState state)
        {
            if (m_BinVisualState == state)
            {
                return;
            }

            m_BinVisualState = state;
            OnBinVisualStateChanged?.Invoke(state);
        }

        public bool TryTrashPlate(
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            bool isBomb,
            int laneIndex,
            bool isBossSpawned)
        {
            PlateOutcome outcome;
            int goldDelta;
            int hygieneDelta;
            bool accurate;
            bool breaksCombo;

            if (isBomb || defect == DefectCategory.E)
            {
                outcome = PlateOutcome.TrashedBomb;
                goldDelta = 50;
                hygieneDelta = ScoreHygieneModel.AccurateTrashHygieneRestore;
                accurate = true;
                breaksCombo = false;
            }
            else if (defect != DefectCategory.None)
            {
                outcome = PlateOutcome.TrashedDefect;
                goldDelta = 25;
                hygieneDelta = ScoreHygieneModel.AccurateTrashHygieneRestore;
                accurate = true;
                breaksCombo = false;
            }
            else
            {
                outcome = PlateOutcome.TrashedGoodPlate;
                goldDelta = 0;
                hygieneDelta = -ScoreHygieneModel.TrashedGoodPlateHygienePenalty;
                accurate = false;
                breaksCombo = true;
            }

            SetVisualState(BinVisualState.Full);

            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                outcome: outcome,
                dish: dish,
                starTier: starTier,
                defectCategory: defect,
                defectClass: defectClass,
                goldDelta: goldDelta,
                hygieneDelta: hygieneDelta,
                laneIndex: laneIndex,
                isAccurateDecision: accurate,
                breaksCombo: breaksCombo,
                usedCrossoverOrShift: false,
                isBossSpawned: isBossSpawned));

            return true;
        }

        public void ForceFinishLevel()
        {
            if (m_Model.IsLevelEnded)
            {
                return;
            }

            EmitLevelEnded();
        }

        private void HandleLevelStarted(LevelStartedEvent evt)
        {
            m_MagnifierRemaining = 0f;
            m_FreezeRemaining = 0f;
            m_Model.ResetForLevel(
                evt.LevelNumber,
                evt.TargetOrders,
                evt.TargetGold,
                evt.RequiredAccuracyPercent,
                m_MaxHygiene);

            SetVisualState(BinVisualState.Closed);
            EventBus<HygieneChangedEvent>.Raise(new HygieneChangedEvent(m_Model.CurrentHygiene, m_Model.MaxHygiene, 0));
            EventBus<ComboChangedEvent>.Raise(new ComboChangedEvent(0, 1f, false, 0));
        }

        private void HandlePlateEvaluated(PlateEvaluatedEvent evt)
        {
            if (m_Model.IsLevelEnded)
            {
                return;
            }

            ScoreHygieneDeltaResult delta = m_Model.RecordPlateEvaluated(evt);

            if (delta.ComboChanged)
            {
                EventBus<ComboChangedEvent>.Raise(delta.ComboEvent);
            }

            if (delta.HygieneChanged)
            {
                EventBus<HygieneChangedEvent>.Raise(delta.HygieneEvent);
            }

            if (evt.GoldDelta != 0)
            {
                RaiseCurrencySync();
            }

            if (delta.ShouldEndLevel)
            {
                EmitLevelEnded();
            }
        }

        private void HandleOrderCompleted(OrderCompletedEvent evt)
        {
            if (m_Model.IsLevelEnded)
            {
                return;
            }

            bool shouldEnd = m_Model.RecordOrderCompleted(evt);
            RaiseCurrencySync();

            if (shouldEnd)
            {
                EmitLevelEnded();
            }
        }

        private void HandleBoosterActivated(BoosterActivatedEvent evt)
        {
            if (evt.Booster == BoosterType.Magnifier)
            {
                m_MagnifierRemaining = evt.DurationSeconds;
            }
            else if (evt.Booster == BoosterType.Freeze)
            {
                m_FreezeRemaining = evt.DurationSeconds;
            }

            m_Model.RecordBoosterUsed(evt.Booster, m_Model.LevelNumber >= 20);
        }

        private void HandleBossAction(BossActionEvent evt)
        {
            if (evt.ActionType == BossActionType.MeiThrowTrap)
            {
                m_Model.RecordBossTrapSpawned();
            }
        }

        private void EmitLevelEnded()
        {
            LevelEndedEvent ended = m_Model.BuildLevelEndedResult();
            EventBus<LevelEndedEvent>.Raise(ended);
        }

        private void RaiseCurrencySync()
        {
            int totalCrabCoins = m_Model.CrabCoinsEarned;
            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out BoosterShopAndRuntime shop))
            {
                totalCrabCoins += shop.CrabCoins;
            }

            EventBus<CurrencyChangedEvent>.Raise(new CurrencyChangedEvent(m_Model.CurrentGold, totalCrabCoins));
        }
    }
}
