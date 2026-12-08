using System;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.Timers;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Renders Otty chef with 6 expressions and 5 skins (DefaultChef + 4 secondary),
    /// using clean tinted badge placeholders when detached Otty PNGs are absent.
    /// </summary>
    public sealed class OttyCharacterView : MonoBehaviour
    {
        [Serializable]
        public struct SkinSpriteSlot
        {
            public OttySkinId skinId;
            public Sprite fallbackSprite;
            [Tooltip("Indexed by (int)OttyExpression (0..5: Neutral, Happy, Excited, Surprised, Sweating, Crying).")]
            public Sprite[] expressions;
        }

        private static readonly string[] s_SkinShortLabels =
        {
            "BẾP TRƯỞNG",
            "CHUỐI VÀNG",
            "KỲ LÂN",
            "KỲ LÂN XÁM",
            "BÁNH NGỌT"
        };

        private static readonly Color[] s_SkinBadgeColors =
        {
            ColorSushiPalette.DarkTeal,
            new Color(0.95f, 0.84f, 0.24f, 1f),
            ColorSushiPalette.BrightTurquoise,
            ColorSushiPalette.SlateGray,
            ColorSushiPalette.PalePeach
        };

        private static readonly string[] s_ExpressionLabels =
        {
            "BÌNH TĨNH",
            "VUI VẺ!",
            "HỨNG KHỞI!",
            "GIẬT MÌNH!",
            "CĂNG THẲNG",
            "MẾU MÁO"
        };

        private static readonly Color[] s_ExpressionColors =
        {
            ColorSushiPalette.WarmTaupe,
            ColorSushiPalette.BrightTurquoise,
            ColorSushiPalette.VibrantOrange,
            ColorSushiPalette.PalePeach,
            new Color(0.75f, 0.65f, 0.28f, 1f),
            ColorSushiPalette.DeepMaroon
        };

        [Header("UI Targets")]
        [SerializeField] private Image ottyPortraitImage;
        [SerializeField] private Image skinBadgeImage;
        [SerializeField] private Image expressionRingImage;
        [SerializeField] private Text skinBadgeText;
        [SerializeField] private Text expressionText;

        [Header("Skin & Expression Sprites")]
        [SerializeField] private SkinSpriteSlot[] skinSlots = new SkinSpriteSlot[5];
        [SerializeField] private float transientReactionSeconds = 1.5f;

        private OttySkinId m_CurrentSkin = OttySkinId.DefaultChef;
        private OttyExpression m_BaseExpression = OttyExpression.Neutral;
        private OttyExpression m_ActiveExpression = OttyExpression.Neutral;
        private CountdownTimer m_ReactionTimer;
        private IConveyorController m_Conveyor;
        private float m_StressPollTimer;
        private bool m_LowHygiene;
        private bool m_HighCombo;

        private EventBinding<LevelStartedEvent> m_LevelStartedBinding;
        private EventBinding<OrderCompletedEvent> m_OrderCompletedBinding;
        private EventBinding<ComboChangedEvent> m_ComboBinding;
        private EventBinding<BombExplodedEvent> m_BombBinding;
        private EventBinding<LaneDirectionWarningEvent> m_LaneWarningBinding;
        private EventBinding<BossActionEvent> m_BossBinding;
        private EventBinding<HygieneChangedEvent> m_HygieneBinding;
        private EventBinding<LevelEndedEvent> m_LevelEndedBinding;
        private EventBinding<OttySkinChangedEvent> m_SkinBinding;
        private EventBinding<OttyExpressionChangedEvent> m_ExpressionBinding;

        public OttySkinId CurrentSkin => m_CurrentSkin;
        public OttyExpression CurrentExpression => m_ActiveExpression;

        private void Awake()
        {
            m_ReactionTimer = new CountdownTimer(transientReactionSeconds, useUnscaledTime: false, autoRegister: false);

            m_LevelStartedBinding = new EventBinding<LevelStartedEvent>(OnLevelStarted);
            m_OrderCompletedBinding = new EventBinding<OrderCompletedEvent>(OnOrderCompleted);
            m_ComboBinding = new EventBinding<ComboChangedEvent>(OnComboChanged);
            m_BombBinding = new EventBinding<BombExplodedEvent>(OnBombExploded);
            m_LaneWarningBinding = new EventBinding<LaneDirectionWarningEvent>(OnLaneWarning);
            m_BossBinding = new EventBinding<BossActionEvent>(OnBossAction);
            m_HygieneBinding = new EventBinding<HygieneChangedEvent>(OnHygieneChanged);
            m_LevelEndedBinding = new EventBinding<LevelEndedEvent>(OnLevelEnded);
            m_SkinBinding = new EventBinding<OttySkinChangedEvent>(OnSkinChanged);
            m_ExpressionBinding = new EventBinding<OttyExpressionChangedEvent>(OnExpressionForced);
        }

        private void OnEnable()
        {
            EventBus<LevelStartedEvent>.Register(m_LevelStartedBinding);
            EventBus<OrderCompletedEvent>.Register(m_OrderCompletedBinding);
            EventBus<ComboChangedEvent>.Register(m_ComboBinding);
            EventBus<BombExplodedEvent>.Register(m_BombBinding);
            EventBus<LaneDirectionWarningEvent>.Register(m_LaneWarningBinding);
            EventBus<BossActionEvent>.Register(m_BossBinding);
            EventBus<HygieneChangedEvent>.Register(m_HygieneBinding);
            EventBus<LevelEndedEvent>.Register(m_LevelEndedBinding);
            EventBus<OttySkinChangedEvent>.Register(m_SkinBinding);
            EventBus<OttyExpressionChangedEvent>.Register(m_ExpressionBinding);
            RefreshVisuals();
        }

        private void OnDisable()
        {
            EventBus<LevelStartedEvent>.Deregister(m_LevelStartedBinding);
            EventBus<OrderCompletedEvent>.Deregister(m_OrderCompletedBinding);
            EventBus<ComboChangedEvent>.Deregister(m_ComboBinding);
            EventBus<BombExplodedEvent>.Deregister(m_BombBinding);
            EventBus<LaneDirectionWarningEvent>.Deregister(m_LaneWarningBinding);
            EventBus<BossActionEvent>.Deregister(m_BossBinding);
            EventBus<HygieneChangedEvent>.Deregister(m_HygieneBinding);
            EventBus<LevelEndedEvent>.Deregister(m_LevelEndedBinding);
            EventBus<OttySkinChangedEvent>.Deregister(m_SkinBinding);
            EventBus<OttyExpressionChangedEvent>.Deregister(m_ExpressionBinding);
            m_ReactionTimer?.Pause();
        }

        private void OnDestroy()
        {
            m_ReactionTimer?.Dispose();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (m_ReactionTimer != null && m_ReactionTimer.IsRunning)
            {
                m_ReactionTimer.Tick(dt);
                if (m_ReactionTimer.IsFinished && m_ActiveExpression != m_BaseExpression)
                {
                    m_ActiveExpression = m_BaseExpression;
                    RefreshVisuals();
                }
            }

            m_StressPollTimer -= dt;
            if (m_StressPollTimer <= 0f)
            {
                m_StressPollTimer = 0.2f;
                RefreshStressExpression();
            }
        }

        public void RefreshStressExpression()
        {
            if (m_Conveyor == null && ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.TryGet(out m_Conveyor);
            }

            bool conveyorStress = m_Conveyor != null && m_Conveyor.HasStressCondition;
            OttyExpression desiredBase = m_HighCombo
                ? OttyExpression.Excited
                : ((m_LowHygiene || conveyorStress) ? OttyExpression.Sweating : OttyExpression.Neutral);

            if (desiredBase != m_BaseExpression)
            {
                m_BaseExpression = desiredBase;
                if (m_ReactionTimer == null || !m_ReactionTimer.IsRunning)
                {
                    m_ActiveExpression = m_BaseExpression;
                    RefreshVisuals();
                }
            }
        }

        public void SetSkin(OttySkinId skinId)
        {
            m_CurrentSkin = skinId;
            RefreshVisuals();
        }

        public void SetExpression(OttyExpression expression, bool transient = false)
        {
            m_ActiveExpression = expression;
            if (transient)
            {
                m_ReactionTimer.Reset(transientReactionSeconds);
                m_ReactionTimer.Start();
            }
            else
            {
                m_BaseExpression = expression;
                m_ReactionTimer.Stop();
            }

            RefreshVisuals();
        }

        private void OnLevelStarted(LevelStartedEvent _)
        {
            m_LowHygiene = false;
            m_HighCombo = false;
            m_BaseExpression = OttyExpression.Neutral;
            m_ActiveExpression = OttyExpression.Neutral;
            m_ReactionTimer.Stop();
            RefreshVisuals();
        }

        private void OnOrderCompleted(OrderCompletedEvent _)
        {
            if (m_BaseExpression != OttyExpression.Excited)
            {
                SetExpression(OttyExpression.Happy, transient: true);
            }
        }

        private void OnComboChanged(ComboChangedEvent evt)
        {
            if (evt.IsFrenzyActive || evt.ComboCount >= 10)
            {
                m_HighCombo = true;
                m_BaseExpression = OttyExpression.Excited;
                SetExpression(OttyExpression.Excited, transient: false);
            }
            else if (m_HighCombo && evt.ComboCount < 5)
            {
                m_HighCombo = false;
                RefreshStressExpression();
            }
        }

        private void OnBombExploded(BombExplodedEvent _) => SetExpression(OttyExpression.Crying, transient: true);

        private void OnLaneWarning(LaneDirectionWarningEvent _) => SetExpression(OttyExpression.Surprised, transient: true);

        private void OnBossAction(BossActionEvent _) => SetExpression(OttyExpression.Surprised, transient: true);

        private void OnHygieneChanged(HygieneChangedEvent evt)
        {
            float ratio = evt.MaxHygiene > 0 ? (float)evt.CurrentHygiene / evt.MaxHygiene : 1f;
            m_LowHygiene = ratio <= 0.35f;
            RefreshStressExpression();

            if (evt.Delta <= -50)
            {
                SetExpression(OttyExpression.Crying, transient: true);
            }
        }

        private void OnLevelEnded(LevelEndedEvent evt)
        {
            SetExpression(evt.Passed ? OttyExpression.Excited : OttyExpression.Crying, transient: false);
        }

        private void OnSkinChanged(OttySkinChangedEvent evt) => SetSkin(evt.SkinId);

        private void OnExpressionForced(OttyExpressionChangedEvent evt) => SetExpression(evt.Expression, transient: false);

        private void RefreshVisuals()
        {
            int skinIdx = Mathf.Clamp((int)m_CurrentSkin, 0, 4);
            int exprIdx = Mathf.Clamp((int)m_ActiveExpression, 0, 5);

            Sprite resolvedSprite = ResolveSprite(m_CurrentSkin, exprIdx);
            if (ottyPortraitImage != null)
            {
                ottyPortraitImage.sprite = resolvedSprite;
                ottyPortraitImage.color = resolvedSprite != null
                    ? Color.white
                    : Color.Lerp(s_SkinBadgeColors[skinIdx], s_ExpressionColors[exprIdx], 0.35f);
            }

            if (skinBadgeImage != null)
            {
                bool hasCustomPill = skinBadgeImage.sprite != null && skinBadgeImage.sprite.name != "SharedWhiteSprite";
                skinBadgeImage.color = hasCustomPill ? Color.white : s_SkinBadgeColors[skinIdx];
            }

            if (skinBadgeText != null)
            {
                skinBadgeText.text = s_SkinShortLabels[skinIdx];
            }

            if (expressionRingImage != null)
            {
                expressionRingImage.color = s_ExpressionColors[exprIdx];
            }

            if (expressionText != null)
            {
                expressionText.text = s_ExpressionLabels[exprIdx];
            }
        }

        private Sprite ResolveSprite(OttySkinId skinId, int exprIdx)
        {
            if (skinSlots == null)
            {
                return null;
            }

            for (int i = 0; i < skinSlots.Length; i++)
            {
                if (skinSlots[i].skinId != skinId)
                {
                    continue;
                }

                Sprite[] exprs = skinSlots[i].expressions;
                if (exprs != null && exprIdx >= 0 && exprIdx < exprs.Length && exprs[exprIdx] != null)
                {
                    return exprs[exprIdx];
                }

                if (skinSlots[i].fallbackSprite != null)
                {
                    return skinSlots[i].fallbackSprite;
                }
            }

            return null;
        }
    }
}
