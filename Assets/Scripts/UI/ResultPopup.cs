using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// End-of-level summary popup displaying stars (0..3), score, accuracy, hygiene,
    /// Crab Coins earned, and Retry / Next Level / Level Select actions.
    /// </summary>
    public sealed class ResultPopup : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image resultBackdropImage;
        [SerializeField] private Sprite winBackdropSprite;
        [SerializeField] private Sprite loseBackdropSprite;
        [SerializeField] private GameObject keepTryingBanner;
        [SerializeField] private Image headerBannerImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private Text hygieneText;
        [SerializeField] private Text crabCoinsText;
        [SerializeField] private Image[] starIcons = new Image[3];
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button levelSelectButton;

        private EventBinding<LevelEndedEvent> m_EndedBinding;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private int m_CurrentLevel = 1;
        private bool m_LastPassed;

        private void Awake()
        {
            m_EndedBinding = new EventBinding<LevelEndedEvent>(OnLevelEnded);
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnPhaseChanged);

            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
        }

        private void OnEnable()
        {
            EventBus<LevelEndedEvent>.Register(m_EndedBinding);
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            SetVisible(false);
        }

        private void OnDisable()
        {
            EventBus<LevelEndedEvent>.Deregister(m_EndedBinding);
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
        }

        private void OnDestroy()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(OnLevelSelectClicked);
        }

        private void OnLevelEnded(LevelEndedEvent evt)
        {
            m_CurrentLevel = Mathf.Clamp(evt.LevelNumber, 1, 30);
            m_LastPassed = evt.Passed;

            if (resultBackdropImage != null)
            {
                Sprite target = evt.Passed ? winBackdropSprite : loseBackdropSprite;
                if (target != null)
                {
                    resultBackdropImage.sprite = target;
                    resultBackdropImage.color = Color.white;
                }
            }

            if (keepTryingBanner != null)
            {
                keepTryingBanner.SetActive(!evt.Passed);
            }

            if (headerBannerImage != null && headerBannerImage != resultBackdropImage)
            {
                bool hasCustomFrame = headerBannerImage.sprite != null && headerBannerImage.sprite.name != "SharedWhiteSprite";
                headerBannerImage.color = hasCustomFrame
                    ? Color.white
                    : (evt.Passed ? ColorSushiPalette.DarkTeal : ColorSushiPalette.DeepMaroon);
            }

            if (titleText != null)
            {
                titleText.text = evt.Passed ? $"HOÀN THÀNH MÀN {evt.LevelNumber}!" : $"CHƯA ĐẠT MÀN {evt.LevelNumber}";
            }

            if (scoreText != null) scoreText.text = $"ĐIỂM SỐ: {evt.FinalScore}";
            if (accuracyText != null) accuracyText.text = $"CHÍNH XÁC: {evt.AccuracyPercent:F1}%";
            if (hygieneText != null) hygieneText.text = $"VỆ SINH: {evt.FinalHygiene}";
            if (crabCoinsText != null) crabCoinsText.text = $"+{evt.CrabCoinsEarned} ĐỒNG CUA";

            if (starIcons != null)
            {
                for (int i = 0; i < starIcons.Length; i++)
                {
                    Image star = starIcons[i];
                    if (star == null)
                    {
                        continue;
                    }

                    bool showStars = evt.Passed || keepTryingBanner == null;
                    star.gameObject.SetActive(showStars);
                    if (showStars)
                    {
                        bool hasMockupStar = star.sprite != null && star.sprite.name != "SharedWhiteSprite";
                        star.color = i < evt.StarsEarned
                            ? (hasMockupStar ? Color.white : ColorSushiPalette.VibrantOrange)
                            : (hasMockupStar ? new Color(0.42f, 0.39f, 0.35f, 0.38f) : ColorSushiPalette.SlateGray);
                    }
                }
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.interactable = evt.Passed && m_CurrentLevel < 30;
            }

            SetVisible(true);
        }

        private void OnPhaseChanged(LevelPhaseChangedEvent evt)
        {
            if (evt.Current != LevelPhase.Result)
            {
                SetVisible(false);
            }
        }

        private void OnRetryClicked()
        {
            SetVisible(false);
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.StartLevel(m_CurrentLevel);
            }
        }

        private void OnNextLevelClicked()
        {
            SetVisible(false);
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                int next = m_LastPassed ? Mathf.Min(30, m_CurrentLevel + 1) : m_CurrentLevel;
                game.StartLevel(next);
            }
        }

        private void OnLevelSelectClicked()
        {
            SetVisible(false);
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.ReturnToLevelSelect();
            }

            LevelSelectView levelSelect = FindAnyObjectByType<LevelSelectView>(FindObjectsInactive.Include);
            if (levelSelect != null)
            {
                levelSelect.Show();
            }
        }

        private void SetVisible(bool visible)
        {
            if (panelRoot != null && panelRoot.activeSelf != visible)
            {
                panelRoot.SetActive(visible);
            }
        }
    }
}
