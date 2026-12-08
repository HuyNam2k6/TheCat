using System;
using He.Core.Patterns;
using He.Core.Events;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Orders
{
    public struct MergeSlotState
    {
        public bool IsOccupied;
        public DishType Dish;
        public StarTier StarTier;
        public int SourcePlateCount;
        public bool UsedCrossoverOrShift;
        public int LaneMask;

        public readonly bool IsMerged => SourcePlateCount > 1;
    }

    /// <summary>
    /// Pure C# 3-slot merge table logic for EditMode testing and runtime use.
    /// 1st plate -> 1★; 2nd plate of same DishType -> 2★; 3rd plate of same DishType -> 3★ (supports GoldenSushi 3★).
    /// Different DishType on an occupied slot rejects and leaves the slot intact.
    /// </summary>
    public sealed class MergeSlotModel
    {
        public const int DefaultSlotCount = 3;

        private readonly MergeSlotState[] m_Slots;

        public int SlotCount => m_Slots.Length;

        public MergeSlotModel(int slotCount = DefaultSlotCount)
        {
            m_Slots = new MergeSlotState[Math.Max(1, slotCount)];
        }

        public MergeSlotState GetSlot(int slotIndex)
        {
            if ((uint)slotIndex >= (uint)m_Slots.Length)
            {
                return default;
            }

            return m_Slots[slotIndex];
        }

        public bool TryAddPlate(
            int slotIndex,
            DishType dish,
            StarTier incomingStar = StarTier.OneStar,
            bool usedCrossoverOrShift = false,
            int laneIndex = 0)
        {
            if ((uint)slotIndex >= (uint)m_Slots.Length)
            {
                return false;
            }

            ref MergeSlotState slot = ref m_Slots[slotIndex];
            int laneBit = laneIndex >= 0 && laneIndex < 31 ? (1 << laneIndex) : 0;

            if (!slot.IsOccupied)
            {
                slot.IsOccupied = true;
                slot.Dish = dish;
                slot.StarTier = incomingStar < StarTier.OneStar
                    ? StarTier.OneStar
                    : (incomingStar > StarTier.ThreeStar ? StarTier.ThreeStar : incomingStar);
                slot.SourcePlateCount = 1;
                slot.UsedCrossoverOrShift = usedCrossoverOrShift;
                slot.LaneMask = laneBit;
                return true;
            }

            if (slot.Dish != dish)
            {
                return false;
            }

            if (slot.StarTier >= StarTier.ThreeStar)
            {
                return false;
            }

            int increment = Math.Max(1, (int)incomingStar);
            int mergedTier = Math.Min((int)StarTier.ThreeStar, (int)slot.StarTier + increment);
            slot.StarTier = (StarTier)mergedTier;
            slot.SourcePlateCount++;
            slot.UsedCrossoverOrShift |= usedCrossoverOrShift;
            slot.LaneMask |= laneBit;
            return true;
        }

        /// <summary>
        /// Places into an existing mergeable slot of the same DishType first, or the first empty slot.
        /// Returns the slot index used, or -1 if rejected.
        /// </summary>
        public int TryAddToPreferredSlot(
            DishType dish,
            StarTier incomingStar = StarTier.OneStar,
            bool usedCrossoverOrShift = false,
            int laneIndex = 0)
        {
            for (int i = 0; i < m_Slots.Length; i++)
            {
                if (m_Slots[i].IsOccupied &&
                    m_Slots[i].Dish == dish &&
                    m_Slots[i].StarTier < StarTier.ThreeStar)
                {
                    if (TryAddPlate(i, dish, incomingStar, usedCrossoverOrShift, laneIndex))
                    {
                        return i;
                    }
                }
            }

            for (int i = 0; i < m_Slots.Length; i++)
            {
                if (!m_Slots[i].IsOccupied)
                {
                    if (TryAddPlate(i, dish, incomingStar, usedCrossoverOrShift, laneIndex))
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        public bool ClearSlot(int slotIndex)
        {
            if ((uint)slotIndex >= (uint)m_Slots.Length || !m_Slots[slotIndex].IsOccupied)
            {
                return false;
            }

            m_Slots[slotIndex] = default;
            return true;
        }

        public void ClearAll()
        {
            Array.Clear(m_Slots, 0, m_Slots.Length);
        }
    }

    public sealed class OrderTableMergeController : MonoBehaviour, IOrderDropTarget
    {
        [SerializeField] private bool m_AutoSubmitOnMatch = true;
        [SerializeField] private int m_DefectGoldPenalty = 100;
        [SerializeField] private int m_DefectHygienePenalty = 50;
        [SerializeField] private int m_HazardGoldPenalty = 300;
        [SerializeField] private int m_HazardHygienePenalty = 100;

        private readonly MergeSlotModel m_Model = new(MergeSlotModel.DefaultSlotCount);
        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private OrderBoardController m_OrderBoard;

        public MergeSlotModel Model => m_Model;
        public int SlotCount => m_Model.SlotCount;

        public event Action OnMergeTableChanged;

        private void Awake()
        {
            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(_ => ClearAllSlots());
        }

        private void OnEnable()
        {
            ServiceLocator.Global.Register<IOrderDropTarget>(this, overwrite: true);
            ServiceLocator.Global.Register(this, overwrite: true);
            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            if (ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.Unregister<IOrderDropTarget>();
                ServiceLocator.Global.Unregister<OrderTableMergeController>();
            }
        }

        public MergeSlotState GetSlot(int slotIndex) => m_Model.GetSlot(slotIndex);

        public bool TryAcceptPlate(
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            int laneIndex,
            bool usedCrossoverOrShift,
            bool isBossSpawned)
        {
            if (defect != DefectCategory.None)
            {
                RaiseDefectOrHazardPenalty(dish, starTier, defect, defectClass, laneIndex, usedCrossoverOrShift, isBossSpawned);
                return true;
            }

            OrderBoardController board = ResolveOrderBoard();
            if (board != null && !board.Model.HasActiveOrder && board.TargetOrders <= 0)
            {
                // Keep-only / no-order levels (Lv 1-4): serving clean plates directly to table scores Gold.
                int gold = OrderBoardModel.ComputePlateGold(dish, starTier);
                EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                    outcome: PlateOutcome.ServedCorrect,
                    dish: dish,
                    starTier: starTier,
                    defectCategory: DefectCategory.None,
                    defectClass: DefectClass.None,
                    goldDelta: gold,
                    hygieneDelta: 10,
                    laneIndex: laneIndex,
                    isAccurateDecision: true,
                    breaksCombo: false,
                    usedCrossoverOrShift: usedCrossoverOrShift,
                    isBossSpawned: isBossSpawned));
                OnMergeTableChanged?.Invoke();
                return true;
            }

            if (m_AutoSubmitOnMatch &&
                board != null &&
                board.NeedsDish(dish, starTier) &&
                !HasMergeableSlotFor(dish))
            {
                if (board.TrySubmitDish(dish, starTier, usedMergedDish: false, usedCrossoverOrShift, laneIndex))
                {
                    OnMergeTableChanged?.Invoke();
                    return true;
                }
            }

            int placedSlot = m_Model.TryAddToPreferredSlot(dish, starTier, usedCrossoverOrShift, laneIndex);
            if (placedSlot < 0)
            {
                return false;
            }

            if (m_AutoSubmitOnMatch)
            {
                TrySubmitSlot(placedSlot);
            }

            OnMergeTableChanged?.Invoke();
            return true;
        }

        public bool TryAcceptPlateInSlot(
            int slotIndex,
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            int laneIndex,
            bool usedCrossoverOrShift,
            bool isBossSpawned)
        {
            if (defect != DefectCategory.None)
            {
                RaiseDefectOrHazardPenalty(dish, starTier, defect, defectClass, laneIndex, usedCrossoverOrShift, isBossSpawned);
                return true;
            }

            if (!m_Model.TryAddPlate(slotIndex, dish, starTier, usedCrossoverOrShift, laneIndex))
            {
                return false;
            }

            if (m_AutoSubmitOnMatch)
            {
                TrySubmitSlot(slotIndex);
            }

            OnMergeTableChanged?.Invoke();
            return true;
        }

        public bool TrySubmitSlot(int slotIndex)
        {
            MergeSlotState slot = m_Model.GetSlot(slotIndex);
            if (!slot.IsOccupied)
            {
                return false;
            }

            OrderBoardController board = ResolveOrderBoard();
            if (board == null || !board.NeedsDish(slot.Dish, slot.StarTier))
            {
                return false;
            }

            int firstLane = GetLowestBitIndex(slot.LaneMask);
            if (!board.TrySubmitDish(slot.Dish, slot.StarTier, slot.IsMerged, slot.UsedCrossoverOrShift, firstLane, slot.LaneMask))
            {
                return false;
            }

            m_Model.ClearSlot(slotIndex);
            OnMergeTableChanged?.Invoke();
            return true;
        }

        public void ClearSlot(int slotIndex)
        {
            if (m_Model.ClearSlot(slotIndex))
            {
                OnMergeTableChanged?.Invoke();
            }
        }

        public bool DiscardSlotToTrash(int slotIndex)
        {
            MergeSlotState slot = m_Model.GetSlot(slotIndex);
            if (!slot.IsOccupied)
            {
                return false;
            }

            m_Model.ClearSlot(slotIndex);
            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                outcome: PlateOutcome.TrashedGoodPlate,
                dish: slot.Dish,
                starTier: slot.StarTier,
                defectCategory: DefectCategory.None,
                defectClass: DefectClass.None,
                goldDelta: 0,
                hygieneDelta: -25,
                laneIndex: GetLowestBitIndex(slot.LaneMask),
                isAccurateDecision: false,
                breaksCombo: true,
                usedCrossoverOrShift: slot.UsedCrossoverOrShift,
                isBossSpawned: false));
            OnMergeTableChanged?.Invoke();
            return true;
        }

        public void ClearAllSlots()
        {
            m_Model.ClearAll();
            OnMergeTableChanged?.Invoke();
        }

        private bool HasMergeableSlotFor(DishType dish)
        {
            for (int i = 0; i < m_Model.SlotCount; i++)
            {
                MergeSlotState slot = m_Model.GetSlot(i);
                if (slot.IsOccupied && slot.Dish == dish && slot.StarTier < StarTier.ThreeStar)
                {
                    return true;
                }
            }

            return false;
        }

        private void RaiseDefectOrHazardPenalty(
            DishType dish,
            StarTier starTier,
            DefectCategory defect,
            DefectClass defectClass,
            int laneIndex,
            bool usedCrossoverOrShift,
            bool isBossSpawned)
        {
            bool isHazardOrBomb = defect == DefectCategory.D || defect == DefectCategory.E;
            PlateOutcome outcome = isHazardOrBomb ? PlateOutcome.ServedHazard : PlateOutcome.ServedDefect;
            int goldPenalty = isHazardOrBomb ? m_HazardGoldPenalty : m_DefectGoldPenalty;
            int hygienePenalty = isHazardOrBomb ? m_HazardHygienePenalty : m_DefectHygienePenalty;

            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                outcome: outcome,
                dish: dish,
                starTier: starTier,
                defectCategory: defect,
                defectClass: defectClass,
                goldDelta: -Math.Abs(goldPenalty),
                hygieneDelta: -Math.Abs(hygienePenalty),
                laneIndex: laneIndex,
                isAccurateDecision: false,
                breaksCombo: true,
                usedCrossoverOrShift: usedCrossoverOrShift,
                isBossSpawned: isBossSpawned));
        }

        private OrderBoardController ResolveOrderBoard()
        {
            if (m_OrderBoard == null && ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.TryGet(out m_OrderBoard);
            }

            if (m_OrderBoard == null)
            {
                m_OrderBoard = FindAnyObjectByType<OrderBoardController>();
            }

            return m_OrderBoard;
        }

        private static int GetLowestBitIndex(int mask)
        {
            if (mask == 0)
            {
                return 0;
            }

            for (int i = 0; i < 31; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    return i;
                }
            }

            return 0;
        }
    }
}
