using System;
using He.Core.Events;
using He.Core.Pooling;
using He.Core.Timers;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.Gameplay.Plates
{
    public class PlateController : MonoBehaviour, IPoolable
    {
        public const float BombCountdownDuration = 8f;
        public const int BombGoldPenalty = 200;
        public const int BombHygienePenalty = 50;
        public const float TargetPlateWorldWidth = 1.35f;
        public const float TargetDishWorldWidth = 0.85f;
        private const float FogPlateAlpha = 0.28f;
        private const float DragScale = 1.12f;

        [Header("2D World Visuals (Optional)")]
        [SerializeField] private SpriteRenderer plateRenderer;
        [SerializeField] private SpriteRenderer dishRenderer;
        [SerializeField] private SpriteRenderer magnifierOutlineRenderer;
        [SerializeField] private SpriteRenderer bombLedRenderer;

        [Header("UI Visuals (Optional)")]
        [SerializeField] private Image plateImage;
        [SerializeField] private Image dishImage;
        [SerializeField] private Image magnifierOutlineImage;
        [SerializeField] private Image bombLedImage;
        [SerializeField] private CanvasGroup canvasGroup;

        private CountdownTimer m_BombTimer;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private Action<PlateController> m_ReturnToPoolCallback;
        private Collider2D m_Collider;
        private RectTransform m_RectTransform;

        private bool m_IsFrozen;
        private bool m_IsPhasePaused;
        private bool m_HasExploded;
        private bool m_Initialized;

        public DishType DishType { get; private set; }
        public StarTier StarTier { get; private set; } = StarTier.OneStar;
        public DefectCategory DefectCategory { get; private set; }
        public DefectClass DefectClass { get; private set; }
        public bool IsBomb { get; private set; }
        public float BombRemainingSeconds => IsBomb && m_BombTimer != null ? m_BombTimer.CurrentTime : 0f;
        public bool IsBossSpawned { get; private set; }
        public bool UsedCrossoverOrShift { get; set; }
        public int LaneIndex { get; set; }
        public float NormalizedProgress { get; set; }
        public bool IsBeingDragged { get; private set; }
        public bool IsMagnifierHighlighted { get; private set; }
        public bool IsInFog { get; private set; }

        public bool IsDefectOrHazard => DefectCategory != DefectCategory.None || IsBomb;
        public bool IsFrozen => m_IsFrozen;
        public bool IsPhasePaused => m_IsPhasePaused;
        public bool ExternalBombTick { get; set; }
        public Collider2D CachedCollider => m_Collider;
        public RectTransform CachedRectTransform => m_RectTransform;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
        }

        private void OnDisable()
        {
            if (m_PhaseBinding != null)
            {
                EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            }
        }

        private void Update()
        {
            if (!ExternalBombTick)
            {
                TickBomb(Time.deltaTime);
            }

            UpdateBombLedVisual();
        }

        public void Configure(
            DishType dish,
            StarTier starTier,
            DefectCategory defectCategory,
            DefectClass defectClass,
            bool isBomb,
            bool isBossSpawned,
            int laneIndex,
            float normalizedProgress,
            Sprite plateSprite = null,
            Sprite dishSprite = null,
            Action<PlateController> returnToPoolCallback = null)
        {
            EnsureInitialized();

            DishType = dish;
            StarTier = starTier;
            DefectCategory = isBomb && defectCategory == DefectCategory.None ? DefectCategory.E : defectCategory;
            DefectClass = defectClass;
            IsBomb = isBomb || DefectCategory == DefectCategory.E;
            IsBossSpawned = isBossSpawned;
            UsedCrossoverOrShift = false;
            LaneIndex = laneIndex;
            NormalizedProgress = Mathf.Clamp01(normalizedProgress);
            IsBeingDragged = false;
            IsMagnifierHighlighted = false;
            IsInFog = false;
            m_IsFrozen = false;
            m_HasExploded = false;
            m_ReturnToPoolCallback = returnToPoolCallback;

            ApplySprites(plateSprite, dishSprite);

            if (IsBomb)
            {
                m_BombTimer.Reset(BombCountdownDuration);
                m_BombTimer.Start();
            }
            else
            {
                m_BombTimer.Stop();
                m_BombTimer.Reset(BombCountdownDuration);
            }

            SetMagnifierHighlight(false);
            SetInFog(false);
            UpdateBombLedVisual();
        }

        public void TickBomb(float deltaTime)
        {
            if (!IsBomb || m_HasExploded || m_IsPhasePaused || m_IsFrozen || deltaTime <= 0f)
            {
                return;
            }

            if (m_BombTimer == null || !m_BombTimer.IsRunning)
            {
                return;
            }

            m_BombTimer.Tick(deltaTime);
            if (m_BombTimer.IsFinished)
            {
                ExplodeBomb();
            }
        }

        public void SetMagnifierHighlight(bool active)
        {
            IsMagnifierHighlighted = active && IsDefectOrHazard;

            if (magnifierOutlineRenderer != null)
            {
                if (magnifierOutlineRenderer.gameObject != gameObject &&
                    magnifierOutlineRenderer.gameObject.activeSelf != IsMagnifierHighlighted)
                {
                    magnifierOutlineRenderer.gameObject.SetActive(IsMagnifierHighlighted);
                }

                magnifierOutlineRenderer.enabled = IsMagnifierHighlighted;
                if (IsMagnifierHighlighted)
                {
                    magnifierOutlineRenderer.color = ColorSushiPalette.DeepMaroon;
                }
            }

            if (magnifierOutlineImage != null)
            {
                magnifierOutlineImage.enabled = IsMagnifierHighlighted;
                if (IsMagnifierHighlighted)
                {
                    magnifierOutlineImage.color = ColorSushiPalette.DeepMaroon;
                }
            }
        }

        public void SetInFog(bool inFog)
        {
            IsInFog = inFog;
            ApplyPlateVisibilityVisuals();
        }

        public void SetFrozen(bool frozen)
        {
            m_IsFrozen = frozen;
        }

        public void SetPhasePaused(bool paused)
        {
            m_IsPhasePaused = paused;
        }

        public void SetBeingDragged(bool dragging)
        {
            IsBeingDragged = dragging;
            transform.localScale = dragging ? Vector3.one * DragScale : Vector3.one;
        }

        public void ReturnToPool()
        {
            if (m_ReturnToPoolCallback != null)
            {
                m_ReturnToPoolCallback.Invoke(this);
            }
            else
            {
                OnReturnToPool();
                gameObject.SetActive(false);
            }
        }

        public void OnSpawnFromPool()
        {
            EnsureInitialized();
            ResetAllState();
        }

        public void OnReturnToPool()
        {
            ResetAllState();
            m_ReturnToPoolCallback = null;
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;
            m_Collider = GetComponent<Collider2D>();
            m_RectTransform = transform as RectTransform;
            m_BombTimer = new CountdownTimer(BombCountdownDuration, useUnscaledTime: false, autoRegister: false);
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            m_IsPhasePaused = evt.Current == LevelPhase.Paused
                || evt.Current == LevelPhase.IntroCutscene
                || evt.Current == LevelPhase.Result;
        }

        private void ExplodeBomb()
        {
            if (m_HasExploded)
            {
                return;
            }

            m_HasExploded = true;
            m_BombTimer.Stop();

            EventBus<BombExplodedEvent>.Raise(new BombExplodedEvent(LaneIndex, BombGoldPenalty, BombHygienePenalty));
            EventBus<PlateEvaluatedEvent>.Raise(new PlateEvaluatedEvent(
                PlateOutcome.BombExploded,
                DishType,
                StarTier,
                DefectCategory,
                DefectClass,
                goldDelta: -BombGoldPenalty,
                hygieneDelta: -BombHygienePenalty,
                laneIndex: LaneIndex,
                isAccurateDecision: false,
                breaksCombo: true,
                usedCrossoverOrShift: UsedCrossoverOrShift,
                isBossSpawned: IsBossSpawned));

            ReturnToPool();
        }

        private void ResetAllState()
        {
            if (m_BombTimer != null)
            {
                m_BombTimer.Stop();
                m_BombTimer.Reset(BombCountdownDuration);
            }

            DishType = default;
            StarTier = StarTier.OneStar;
            DefectCategory = DefectCategory.None;
            DefectClass = DefectClass.None;
            IsBomb = false;
            IsBossSpawned = false;
            UsedCrossoverOrShift = false;
            LaneIndex = 0;
            NormalizedProgress = 0f;
            IsBeingDragged = false;
            IsMagnifierHighlighted = false;
            IsInFog = false;
            m_IsFrozen = false;
            m_IsPhasePaused = false;
            m_HasExploded = false;
            ExternalBombTick = false;

            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;

            SetMagnifierHighlight(false);
            ApplyPlateVisibilityVisuals();
            SetBombLedEnabled(false, 0f);
        }

        private void ApplySprites(Sprite plateSprite, Sprite dishSprite)
        {
            if (plateRenderer != null && plateSprite != null)
            {
                plateRenderer.sprite = plateSprite;
                if (plateRenderer.gameObject != gameObject)
                {
                    FitRendererWidth(plateRenderer.transform, plateSprite, TargetPlateWorldWidth);
                }
            }

            if (dishRenderer != null)
            {
                dishRenderer.sprite = dishSprite;
                dishRenderer.enabled = dishSprite != null;
                if (dishSprite != null && dishRenderer.gameObject != gameObject)
                {
                    dishRenderer.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                    FitRendererWidth(dishRenderer.transform, dishSprite, TargetDishWorldWidth);
                }
            }

            if (plateImage != null && plateSprite != null)
            {
                plateImage.sprite = plateSprite;
            }

            if (dishImage != null)
            {
                dishImage.sprite = dishSprite;
                dishImage.enabled = dishSprite != null;
            }
        }

        private static void FitRendererWidth(Transform target, Sprite sprite, float desiredWorldWidth)
        {
            if (target == null || sprite == null)
            {
                return;
            }

            float srcWidth = sprite.bounds.size.x;
            if (srcWidth > 0.001f)
            {
                float s = desiredWorldWidth / srcWidth;
                target.localScale = new Vector3(s, s, 1f);
            }
        }

        private void ApplyPlateVisibilityVisuals()
        {
            float alpha = IsInFog ? FogPlateAlpha : 1f;
            Color tint = IsInFog
                ? new Color(ColorSushiPalette.SlateGray.r, ColorSushiPalette.SlateGray.g, ColorSushiPalette.SlateGray.b, alpha)
                : Color.white;

            if (plateRenderer != null)
            {
                plateRenderer.color = tint;
            }

            if (dishRenderer != null)
            {
                dishRenderer.color = tint;
            }

            if (plateImage != null)
            {
                plateImage.color = tint;
            }

            if (dishImage != null)
            {
                dishImage.color = tint;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = alpha;
            }
        }

        private void UpdateBombLedVisual()
        {
            if (!IsBomb)
            {
                SetBombLedEnabled(false, 0f);
                return;
            }

            float pulse = Mathf.PingPong(Time.time * 4f, 1f);
            float minAlpha = IsInFog ? 0.2f : 0.55f;
            float maxAlpha = IsInFog ? 0.55f : 1f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, pulse);
            SetBombLedEnabled(true, alpha);
        }

        private void SetBombLedEnabled(bool visible, float alpha)
        {
            Color ledColor = new Color(1f, 0.15f, 0.12f, alpha);

            if (bombLedRenderer != null)
            {
                if (bombLedRenderer.gameObject != gameObject &&
                    bombLedRenderer.gameObject.activeSelf != visible)
                {
                    bombLedRenderer.gameObject.SetActive(visible);
                }

                bombLedRenderer.enabled = visible;
                if (visible)
                {
                    bombLedRenderer.color = ledColor;
                }
            }

            if (bombLedImage != null)
            {
                bombLedImage.enabled = visible;
                if (visible)
                {
                    bombLedImage.color = ledColor;
                }
            }
        }
    }
}
