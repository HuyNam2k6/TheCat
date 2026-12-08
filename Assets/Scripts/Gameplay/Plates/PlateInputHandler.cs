using System.Collections.Generic;
using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using Ottershi.Gameplay.Conveyor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ottershi.Gameplay.Plates
{
    public class PlateInputHandler : MonoBehaviour
    {
        public const int SwipeMissHygienePenalty = 50;

        [SerializeField] private Camera worldCamera;
        [SerializeField] private Camera uiCamera;
        [SerializeField] private ConveyorManager conveyorManager;
        [SerializeField] private PlateSpawner plateSpawner;
        [SerializeField] private LayerMask plateLayerMask = ~0;

        [Header("Drop Targets (Optional - auto-resolved via ServiceLocator if unset)")]
        [SerializeField] private MonoBehaviour trashBinTargetComponent;
        [SerializeField] private RectTransform trashBinRect;
        [SerializeField] private Collider2D trashBinCollider;
        [SerializeField] private MonoBehaviour orderDropTargetComponent;
        [SerializeField] private RectTransform orderTableRect;
        [SerializeField] private Collider2D orderTableCollider;

        private readonly Collider2D[] m_OverlapBuffer = new Collider2D[16];
        private ContactFilter2D m_PlateContactFilter;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;

        private ITrashBinTarget m_TrashBinTarget;
        private IOrderDropTarget m_OrderDropTarget;
        private PlateController m_DraggedPlate;
        private bool m_IsHoveringTrash;
        private bool m_IsInputBlocked;
        private bool m_Initialized;

        public PlateController DraggedPlate => m_DraggedPlate;
        public bool IsHoveringTrash => m_IsHoveringTrash;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out IGameController game))
            {
                m_IsInputBlocked = game.CurrentPhase != LevelPhase.Playing && game.CurrentPhase != LevelPhase.Frenzy;
            }
        }

        private void OnDisable()
        {
            if (m_PhaseBinding != null)
            {
                EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            }

            CancelActiveDrag();
        }

        private void Update()
        {
            if (m_IsInputBlocked)
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 screenPos = pointer.position.ReadValue();

            if (m_DraggedPlate == null)
            {
                if (pointer.press.wasPressedThisFrame)
                {
                    PlateController hitPlate = HitTestPlate(screenPos);
                    if (hitPlate != null)
                    {
                        BeginDrag(hitPlate, screenPos);
                    }
                }

                return;
            }

            if (!m_DraggedPlate.gameObject.activeInHierarchy)
            {
                CancelActiveDrag();
                return;
            }

            if (pointer.press.isPressed)
            {
                UpdateDrag(screenPos);
            }

            if (pointer.press.wasReleasedThisFrame || !pointer.press.isPressed)
            {
                EndDrag(screenPos);
            }
        }

        public void SetTargets(
            ITrashBinTarget trashTarget,
            RectTransform trashRect,
            Collider2D trashCol,
            IOrderDropTarget orderTarget,
            RectTransform orderRect,
            Collider2D orderCol)
        {
            m_TrashBinTarget = trashTarget;
            trashBinRect = trashRect;
            trashBinCollider = trashCol;
            m_OrderDropTarget = orderTarget;
            orderTableRect = orderRect;
            orderTableCollider = orderCol;
        }

        public void BeginDrag(PlateController plate, Vector2 screenPos)
        {
            if (plate == null)
            {
                return;
            }

            m_DraggedPlate = plate;
            m_DraggedPlate.SetBeingDragged(true);
            m_IsHoveringTrash = false;
            UpdateDrag(screenPos);
        }

        public void UpdateDrag(Vector2 screenPos)
        {
            if (m_DraggedPlate == null)
            {
                return;
            }

            MovePlateToScreenPoint(m_DraggedPlate, screenPos);

            ResolveTargets();
            Vector3 worldPos = ScreenToWorldPoint(screenPos);
            bool overTrash = IsPointOverTarget(screenPos, worldPos, trashBinRect, trashBinCollider, uiCamera);
            if (overTrash != m_IsHoveringTrash)
            {
                m_IsHoveringTrash = overTrash;
                m_TrashBinTarget?.SetVisualState(overTrash ? BinVisualState.OpenHover : BinVisualState.Open);
            }
        }

        public void EndDrag(Vector2 screenPos)
        {
            if (m_DraggedPlate == null)
            {
                return;
            }

            PlateController plate = m_DraggedPlate;
            m_DraggedPlate = null;
            m_IsHoveringTrash = false;

            ResolveTargets();
            Vector3 worldPos = ScreenToWorldPoint(screenPos);
            bool overTrash = IsPointOverTarget(screenPos, worldPos, trashBinRect, trashBinCollider, uiCamera);
            bool overOrder = !overTrash && IsPointOverTarget(screenPos, worldPos, orderTableRect, orderTableCollider, uiCamera);

            HandleDropResult(plate, overTrash, overOrder);
        }

        public bool HandleDropResult(PlateController plate, bool overTrashBin, bool overOrderTable)
        {
            if (plate == null)
            {
                return false;
            }

            ResolveTargets();
            plate.SetBeingDragged(false);

            if (overTrashBin)
            {
                m_TrashBinTarget?.TryTrashPlate(
                    plate.DishType,
                    plate.StarTier,
                    plate.DefectCategory,
                    plate.DefectClass,
                    plate.IsBomb,
                    plate.LaneIndex,
                    plate.IsBossSpawned);

                m_TrashBinTarget?.SetVisualState(BinVisualState.Closed);
                plate.ReturnToPool();
                return true;
            }

            if (overOrderTable)
            {
                m_TrashBinTarget?.SetVisualState(BinVisualState.Closed);
                bool accepted = m_OrderDropTarget != null && m_OrderDropTarget.TryAcceptPlate(
                    plate.DishType,
                    plate.StarTier,
                    plate.DefectCategory,
                    plate.DefectClass,
                    plate.LaneIndex,
                    plate.UsedCrossoverOrShift,
                    plate.IsBossSpawned);

                if (accepted)
                {
                    plate.ReturnToPool();
                    return true;
                }

                // Rejected by merge slot (e.g., different dish type or full table): snap back onto belt immediately (even if Frozen).
                SnapPlateBackToBelt(plate);
                return false;
            }

            m_TrashBinTarget?.SetVisualState(BinVisualState.Closed);

            bool wasDefect = plate.DefectCategory != DefectCategory.None;
            bool wasBomb = plate.IsBomb;
            EventBus<SwipeMissEvent>.Raise(new SwipeMissEvent(
                SwipeMissHygienePenalty,
                plate.DishType,
                wasDefect,
                wasBomb));

            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                PlateOutcome.SwipeMiss,
                plate.DishType,
                plate.StarTier,
                plate.DefectCategory,
                plate.DefectClass,
                goldDelta: 0,
                hygieneDelta: -SwipeMissHygienePenalty,
                laneIndex: plate.LaneIndex,
                isAccurateDecision: false,
                breaksCombo: true,
                usedCrossoverOrShift: plate.UsedCrossoverOrShift,
                isBossSpawned: plate.IsBossSpawned));

            plate.ReturnToPool();
            return false;
        }

        private PlateController HitTestPlate(Vector2 screenPos)
        {
            Camera cam = ResolveWorldCamera();
            if (cam != null)
            {
                Vector3 worldPos = ScreenToWorldPoint(screenPos);
                int hits = Physics2D.OverlapPoint(new Vector2(worldPos.x, worldPos.y), m_PlateContactFilter, m_OverlapBuffer);
                for (int i = 0; i < hits; i++)
                {
                    Collider2D col = m_OverlapBuffer[i];
                    if (col != null && col.TryGetComponent(out PlateController plate) && plate.gameObject.activeInHierarchy)
                    {
                        return plate;
                    }
                }
            }

            IReadOnlyList<PlateController> activePlates = GetActivePlatesList();
            if (activePlates != null)
            {
                for (int i = activePlates.Count - 1; i >= 0; i--)
                {
                    PlateController plate = activePlates[i];
                    if (plate == null || !plate.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    RectTransform rect = plate.CachedRectTransform;
                    if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, uiCamera))
                    {
                        return plate;
                    }
                }
            }

            return null;
        }

        private void MovePlateToScreenPoint(PlateController plate, Vector2 screenPos)
        {
            RectTransform rect = plate.CachedRectTransform;
            if (rect != null)
            {
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(rect, screenPos, uiCamera, out Vector3 uiWorldPos))
                {
                    rect.position = uiWorldPos;
                    return;
                }
            }

            Camera cam = ResolveWorldCamera();
            if (cam != null)
            {
                Vector3 worldPos = ScreenToWorldPoint(screenPos);
                worldPos.z = plate.transform.position.z;
                plate.transform.position = worldPos;
            }
        }

        private Vector3 ScreenToWorldPoint(Vector2 screenPos)
        {
            Camera cam = ResolveWorldCamera();
            if (cam == null)
            {
                return new Vector3(screenPos.x, screenPos.y, 0f);
            }

            float distance = Mathf.Abs(cam.transform.position.z);
            Vector3 wp = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distance));
            wp.z = 0f;
            return wp;
        }

        private static bool IsPointOverTarget(
            Vector2 screenPos,
            Vector3 worldPos,
            RectTransform rect,
            Collider2D col,
            Camera cam)
        {
            if (col != null && col.OverlapPoint(new Vector2(worldPos.x, worldPos.y)))
            {
                return true;
            }

            if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, cam))
            {
                return true;
            }

            return false;
        }

        private IReadOnlyList<PlateController> GetActivePlatesList()
        {
            if (plateSpawner != null)
            {
                return plateSpawner.ActivePlates;
            }

            if (conveyorManager != null && conveyorManager.Spawner != null)
            {
                plateSpawner = conveyorManager.Spawner;
                return plateSpawner.ActivePlates;
            }

            return null;
        }

        private Camera ResolveWorldCamera()
        {
            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            return worldCamera;
        }

        private void ResolveTargets()
        {
            if (m_TrashBinTarget == null)
            {
                if (trashBinTargetComponent is ITrashBinTarget serializedTrash)
                {
                    m_TrashBinTarget = serializedTrash;
                }
                else if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out ITrashBinTarget globalTrash))
                {
                    m_TrashBinTarget = globalTrash;
                }

                if (m_TrashBinTarget is Component trashComp)
                {
                    if (trashBinRect == null)
                    {
                        trashBinRect = trashComp.transform as RectTransform;
                    }

                    if (trashBinCollider == null)
                    {
                        trashBinCollider = trashComp.GetComponent<Collider2D>();
                    }
                }
            }

            if (m_OrderDropTarget == null)
            {
                if (orderDropTargetComponent is IOrderDropTarget serializedOrder)
                {
                    m_OrderDropTarget = serializedOrder;
                }
                else if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out IOrderDropTarget globalOrder))
                {
                    m_OrderDropTarget = globalOrder;
                }

                if (m_OrderDropTarget is Component orderComp)
                {
                    if (orderTableRect == null)
                    {
                        orderTableRect = orderComp.transform as RectTransform;
                    }

                    if (orderTableCollider == null)
                    {
                        orderTableCollider = orderComp.GetComponent<Collider2D>();
                    }
                }
            }
        }

        private void CancelActiveDrag()
        {
            if (m_DraggedPlate != null)
            {
                PlateController released = m_DraggedPlate;
                released.SetBeingDragged(false);
                m_DraggedPlate = null;
                SnapPlateBackToBelt(released);
            }

            if (m_IsHoveringTrash)
            {
                m_IsHoveringTrash = false;
                m_TrashBinTarget?.SetVisualState(BinVisualState.Closed);
            }
        }

        private void SnapPlateBackToBelt(PlateController plate)
        {
            if (plate == null || !plate.gameObject.activeInHierarchy)
            {
                return;
            }

            if (conveyorManager != null)
            {
                plate.transform.position = conveyorManager.EvaluateLaneWorldPosition(plate.LaneIndex, plate.NormalizedProgress);
                return;
            }

            if (ServiceLocator.HasGlobal && ServiceLocator.Global.TryGet(out IConveyorController globalConveyor))
            {
                plate.transform.position = globalConveyor.EvaluateLaneWorldPosition(plate.LaneIndex, plate.NormalizedProgress);
                return;
            }

            conveyorManager = FindAnyObjectByType<ConveyorManager>();
            if (conveyorManager != null)
            {
                plate.transform.position = conveyorManager.EvaluateLaneWorldPosition(plate.LaneIndex, plate.NormalizedProgress);
            }
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            m_IsInputBlocked = evt.Current != LevelPhase.Playing
                && evt.Current != LevelPhase.Frenzy;

            if (m_IsInputBlocked)
            {
                CancelActiveDrag();
            }
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);
            m_PlateContactFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = plateLayerMask,
                useTriggers = true
            };

            if (conveyorManager == null)
            {
                conveyorManager = GetComponent<ConveyorManager>();
            }

            if (plateSpawner == null && conveyorManager != null)
            {
                plateSpawner = conveyorManager.Spawner;
            }
        }
    }
}
