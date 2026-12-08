using System;
using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Orders
{
    public readonly struct OrderSubmissionOutcome
    {
        public readonly bool Accepted;
        public readonly bool OrderCompleted;
        public readonly int PlateGoldReward;
        public readonly OrderCompletedEvent CompletedEvent;

        public OrderSubmissionOutcome(
            bool accepted,
            bool orderCompleted,
            int plateGoldReward,
            OrderCompletedEvent completedEvent)
        {
            Accepted = accepted;
            OrderCompleted = orderCompleted;
            PlateGoldReward = plateGoldReward;
            CompletedEvent = completedEvent;
        }
    }

    /// <summary>
    /// Pure C# order generation and fulfillment model for EditMode testing and runtime use.
    /// </summary>
    public sealed class OrderBoardModel
    {
        public const int MaxOrderItems = 3;

        private static readonly DishType[] s_StandardDishes =
        {
            DishType.SalmonNigiri,
            DishType.TunaNigiri,
            DishType.EbiNigiri,
            DishType.UnagiNigiri,
            DishType.TamagoNigiri,
            DishType.AvocadoMaki,
            DishType.SalmonAvocadoRoll,
            DishType.SesameCaliforniaRoll,
            DishType.TobikoRoll,
            DishType.IkuraGunkan
        };

        private readonly List<OrderItemSpec> m_ActiveItems = new(MaxOrderItems);
        private readonly bool[] m_FulfilledFlags = new bool[MaxOrderItems];
        private readonly System.Random m_Rng;

        private int m_LevelNumber = 1;
        private int m_TargetOrders;
        private int m_CompletedOrders;
        private bool m_UsedMergedDish;
        private bool m_UsedCrossoverDish;
        private bool m_IncludedGoldenSushi;
        private int m_LaneMask;

        public int LevelNumber => m_LevelNumber;
        public int TargetOrders => m_TargetOrders;
        public int CompletedOrders => m_CompletedOrders;
        public IReadOnlyList<OrderItemSpec> ActiveItems => m_ActiveItems;
        public bool HasActiveOrder => m_ActiveItems.Count > 0;

        public OrderBoardModel(int seed = 1337)
        {
            m_Rng = new System.Random(seed);
        }

        public bool IsItemFulfilled(int index)
        {
            return index >= 0 && index < m_ActiveItems.Count && m_FulfilledFlags[index];
        }

        public void ConfigureLevel(int levelNumber, int targetOrders)
        {
            m_LevelNumber = Math.Clamp(levelNumber, 1, 30);
            m_TargetOrders = Math.Max(0, targetOrders);
            m_CompletedOrders = 0;
            ResetOrderTracking();

            if (ShouldGenerateOrdersForLevel(m_LevelNumber, m_TargetOrders))
            {
                GenerateNextOrder();
            }
            else
            {
                m_ActiveItems.Clear();
            }
        }

        public void SetCustomOrder(params OrderItemSpec[] items)
        {
            m_ActiveItems.Clear();
            ResetOrderTracking();

            if (items == null)
            {
                return;
            }

            int count = Math.Min(MaxOrderItems, items.Length);
            for (int i = 0; i < count; i++)
            {
                m_ActiveItems.Add(items[i]);
            }
        }

        public bool NeedsDish(DishType dish, StarTier starTier)
        {
            for (int i = 0; i < m_ActiveItems.Count; i++)
            {
                if (!m_FulfilledFlags[i] &&
                    m_ActiveItems[i].dish == dish &&
                    m_ActiveItems[i].starTier == starTier)
                {
                    return true;
                }
            }

            return false;
        }

        public OrderSubmissionOutcome TrySubmitDish(
            DishType dish,
            StarTier starTier,
            bool usedMergedDish,
            bool usedCrossoverOrShift,
            int laneIndex,
            int dishBaseGold = -1,
            int laneMaskOverride = 0)
        {
            int matchIndex = -1;
            for (int i = 0; i < m_ActiveItems.Count; i++)
            {
                if (!m_FulfilledFlags[i] &&
                    m_ActiveItems[i].dish == dish &&
                    m_ActiveItems[i].starTier == starTier)
                {
                    matchIndex = i;
                    break;
                }
            }

            if (matchIndex < 0)
            {
                return new OrderSubmissionOutcome(false, false, 0, default);
            }

            m_FulfilledFlags[matchIndex] = true;
            m_UsedMergedDish |= usedMergedDish;
            m_UsedCrossoverDish |= usedCrossoverOrShift;
            if (dish == DishType.GoldenSushi)
            {
                m_IncludedGoldenSushi = true;
            }

            if (laneMaskOverride != 0)
            {
                m_LaneMask |= laneMaskOverride;
            }
            else if (laneIndex >= 0 && laneIndex < 31)
            {
                m_LaneMask |= 1 << laneIndex;
            }

            int plateGold = ComputePlateGold(dish, starTier, dishBaseGold);
            if (!AreAllItemsFulfilled())
            {
                return new OrderSubmissionOutcome(true, false, plateGold, default);
            }

            int orderIndex = m_CompletedOrders;
            m_CompletedOrders++;

            StarTier highestStar = StarTier.OneStar;
            for (int i = 0; i < m_ActiveItems.Count; i++)
            {
                if (m_ActiveItems[i].starTier > highestStar)
                {
                    highestStar = m_ActiveItems[i].starTier;
                }
            }

            int itemCount = m_ActiveItems.Count;
            int orderBonusGold = ComputeOrderBonusGold(itemCount, highestStar, m_IncludedGoldenSushi);
            int crabCoinsReward = ComputeCrabCoinsReward(itemCount, highestStar, m_IncludedGoldenSushi);

            var completedEvent = new OrderCompletedEvent(
                orderIndex: orderIndex,
                itemCount: itemCount,
                highestStar: highestStar,
                goldReward: orderBonusGold,
                crabCoinsReward: crabCoinsReward,
                isDoubleOrMultiOrder: itemCount >= 2,
                usedMergedDish: m_UsedMergedDish,
                usedCrossoverDish: m_UsedCrossoverDish,
                includedGoldenSushi: m_IncludedGoldenSushi,
                laneMask: m_LaneMask);

            if (m_TargetOrders <= 0 || m_CompletedOrders < m_TargetOrders)
            {
                GenerateNextOrder();
            }
            else
            {
                m_ActiveItems.Clear();
                ResetOrderTracking();
            }

            return new OrderSubmissionOutcome(true, true, plateGold, completedEvent);
        }

        public void GenerateNextOrder()
        {
            m_ActiveItems.Clear();
            ResetOrderTracking();

            if (m_LevelNumber == 30 && m_TargetOrders > 0 && m_CompletedOrders >= m_TargetOrders - 1)
            {
                GenerateFinalOrderLv30();
                return;
            }

            if (m_LevelNumber == 5 && m_CompletedOrders == 0)
            {
                m_ActiveItems.Add(new OrderItemSpec(DishType.SalmonNigiri, StarTier.OneStar));
                return;
            }

            int itemCount = GetItemCountForLevel(m_LevelNumber);
            for (int i = 0; i < itemCount; i++)
            {
                DishType dish = PickDishForLevel(m_LevelNumber, i);
                StarTier tier = PickStarTierForLevel(m_LevelNumber, i);
                if (dish == DishType.GoldenSushi)
                {
                    tier = StarTier.ThreeStar;
                }

                m_ActiveItems.Add(new OrderItemSpec(dish, tier));
            }
        }

        public void GenerateFinalOrderLv30()
        {
            m_ActiveItems.Clear();
            ResetOrderTracking();
            m_ActiveItems.Add(new OrderItemSpec(DishType.SalmonNigiri, StarTier.OneStar));
            m_ActiveItems.Add(new OrderItemSpec(DishType.TunaNigiri, StarTier.TwoStar));
            m_ActiveItems.Add(new OrderItemSpec(DishType.GoldenSushi, StarTier.ThreeStar));
        }

        private bool AreAllItemsFulfilled()
        {
            if (m_ActiveItems.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < m_ActiveItems.Count; i++)
            {
                if (!m_FulfilledFlags[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void ResetOrderTracking()
        {
            for (int i = 0; i < MaxOrderItems; i++)
            {
                m_FulfilledFlags[i] = false;
            }

            m_UsedMergedDish = false;
            m_UsedCrossoverDish = false;
            m_IncludedGoldenSushi = false;
            m_LaneMask = 0;
        }

        private static bool ShouldGenerateOrdersForLevel(int levelNumber, int targetOrders)
        {
            return levelNumber >= 5 || targetOrders > 0;
        }

        private int GetItemCountForLevel(int levelNumber)
        {
            if (levelNumber <= 7)
            {
                return 1;
            }

            if (levelNumber == 8 || levelNumber == 10)
            {
                return m_Rng.Next(1, 3);
            }

            if (levelNumber <= 21)
            {
                return 2;
            }

            return 3;
        }

        private DishType PickDishForLevel(int levelNumber, int slotIndex)
        {
            if (levelNumber >= 27 && slotIndex == 2 && m_Rng.NextDouble() < 0.20)
            {
                return DishType.GoldenSushi;
            }

            int maxDishPool = levelNumber switch
            {
                <= 5 => 4,
                <= 10 => 7,
                _ => s_StandardDishes.Length
            };

            return s_StandardDishes[m_Rng.Next(0, maxDishPool)];
        }

        private StarTier PickStarTierForLevel(int levelNumber, int slotIndex)
        {
            if (levelNumber < 11)
            {
                return StarTier.OneStar;
            }

            if (levelNumber <= 22)
            {
                if (levelNumber == 13 || levelNumber == 19)
                {
                    return StarTier.TwoStar;
                }

                return m_Rng.NextDouble() < 0.45 ? StarTier.TwoStar : StarTier.OneStar;
            }

            // Lv23+: 1★ / 2★ / 3★ combinations
            if (levelNumber >= 24 && levelNumber <= 25)
            {
                return m_Rng.NextDouble() < 0.45 ? StarTier.ThreeStar : StarTier.TwoStar;
            }

            double roll = m_Rng.NextDouble();
            if (slotIndex == 2 && roll < 0.45)
            {
                return StarTier.ThreeStar;
            }

            if (roll < 0.35)
            {
                return StarTier.OneStar;
            }

            return roll < 0.75 ? StarTier.TwoStar : StarTier.ThreeStar;
        }

        public static int ComputePlateGold(DishType dish, StarTier starTier, int dishBaseGold = -1)
        {
            int baseGold = dishBaseGold > 0
                ? dishBaseGold
                : (dish == DishType.GoldenSushi ? 350 : 100);

            float mult = starTier switch
            {
                StarTier.TwoStar => 2.0f,
                StarTier.ThreeStar => 3.5f,
                _ => 1.0f
            };

            return Mathf.RoundToInt(baseGold * mult);
        }

        private static int ComputeOrderBonusGold(int itemCount, StarTier highestStar, bool includedGoldenSushi)
        {
            int baseBonus = itemCount switch
            {
                2 => 150,
                3 => 300,
                _ => 75
            };

            int starBonus = ((int)highestStar - 1) * 80;
            int goldenBonus = includedGoldenSushi ? 500 : 0;
            return baseBonus + starBonus + goldenBonus;
        }

        private static int ComputeCrabCoinsReward(int itemCount, StarTier highestStar, bool includedGoldenSushi)
        {
            int coins = 10 + ((int)highestStar - 1) * 10 + Math.Max(0, itemCount - 1) * 5;
            if (includedGoldenSushi)
            {
                coins += 30;
            }

            return coins;
        }
    }

    public sealed class OrderBoardController : MonoBehaviour
    {
        private readonly OrderBoardModel m_Model = new();
        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private IDishCatalog m_DishCatalog;

        public OrderBoardModel Model => m_Model;
        public IReadOnlyList<OrderItemSpec> ActiveItems => m_Model.ActiveItems;
        public int CompletedOrders => m_Model.CompletedOrders;
        public int TargetOrders => m_Model.TargetOrders;

        public event Action OnOrderUpdated;

        private void Awake()
        {
            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(HandleLevelStarted);
        }

        private void OnEnable()
        {
            ServiceLocator.Global.Register(this, overwrite: true);
            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<OrderBoardController>();
            }
        }

        public bool NeedsDish(DishType dish, StarTier starTier) => m_Model.NeedsDish(dish, starTier);

        public bool IsItemFulfilled(int index) => m_Model.IsItemFulfilled(index);

        public void ConfigureLevel(int levelNumber, int targetOrders)
        {
            m_Model.ConfigureLevel(levelNumber, targetOrders);
            OnOrderUpdated?.Invoke();
        }

        public bool TrySubmitDish(
            DishType dish,
            StarTier starTier,
            bool usedMergedDish,
            bool usedCrossoverOrShift,
            int laneIndex,
            int laneMaskOverride = 0)
        {
            int baseGold = ResolveBaseGold(dish);
            OrderSubmissionOutcome outcome = m_Model.TrySubmitDish(
                dish,
                starTier,
                usedMergedDish,
                usedCrossoverOrShift,
                laneIndex,
                baseGold,
                laneMaskOverride);

            if (!outcome.Accepted)
            {
                return false;
            }

            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                outcome: PlateOutcome.ServedCorrect,
                dish: dish,
                starTier: starTier,
                defectCategory: DefectCategory.None,
                defectClass: DefectClass.None,
                goldDelta: outcome.PlateGoldReward,
                hygieneDelta: 10,
                laneIndex: laneIndex,
                isAccurateDecision: true,
                breaksCombo: false,
                usedCrossoverOrShift: usedCrossoverOrShift,
                isBossSpawned: false));

            if (outcome.OrderCompleted)
            {
                EventBus<OrderCompletedEvent>.Raise(outcome.CompletedEvent);
            }

            OnOrderUpdated?.Invoke();
            return true;
        }

        private void HandleLevelStarted(LevelStartedEvent evt)
        {
            int effectiveTargetOrders = evt.TargetOrders;
            if (effectiveTargetOrders <= 0 && evt.LevelNumber == 17)
            {
                // Mei Lv17 has Score Target (4500 Gold) but still shows 2-item orders.
                effectiveTargetOrders = 0;
            }

            ConfigureLevel(evt.LevelNumber, effectiveTargetOrders);
            if (evt.LevelNumber == 17 && !m_Model.HasActiveOrder)
            {
                m_Model.GenerateNextOrder();
                OnOrderUpdated?.Invoke();
            }
        }

        private int ResolveBaseGold(DishType dish)
        {
            if (m_DishCatalog == null && ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.TryGet(out m_DishCatalog);
            }

            if (m_DishCatalog != null && m_DishCatalog.TryGetDishVisuals(dish, out _, out _, out int baseGold))
            {
                return baseGold;
            }

            return -1;
        }
    }
}
