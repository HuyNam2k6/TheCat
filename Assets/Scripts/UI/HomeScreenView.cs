using He.Core.Events;
using He.Core.Timers;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Boot Loading Screen -> Homepage ("Let's cook" + "Instructions") before entering LevelSelect.
    /// Automatically hides when any level starts so gameplay/test flows never collide.
    /// </summary>
    public sealed class HomeScreenView : MonoBehaviour
    {
        public const float LoadingDurationSeconds = 1.2f;

        [Header("Panels")]
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject instructPopup;

        [Header("Loading Widgets")]
        [SerializeField] private Image loadingProgressFill;
        [SerializeField] private Button loadingSkipButton;

        [Header("Home & Instructions Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button instructButton;
        [SerializeField] private Button closeInstructButton;

        private CountdownTimer m_LoadingTimer;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private bool m_LoadingDone;

        private void Awake()
        {
            m_LoadingTimer = new CountdownTimer(LoadingDurationSeconds, useUnscaledTime: true, autoRegister: false);
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);

            if (loadingSkipButton != null) loadingSkipButton.onClick.AddListener(FinishLoading);
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (instructButton != null) instructButton.onClick.AddListener(() => SetInstructVisible(true));
            if (closeInstructButton != null) closeInstructButton.onClick.AddListener(() => SetInstructVisible(false));
        }

        private void OnEnable()
        {
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
        }

        private void OnDisable()
        {
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
        }

        private void Start()
        {
            if (loadingPanel != null && loadingPanel.activeSelf)
            {
                m_LoadingTimer.Reset(LoadingDurationSeconds);
                m_LoadingTimer.Start();
            }
        }

        private void OnDestroy()
        {
            if (loadingSkipButton != null) loadingSkipButton.onClick.RemoveListener(FinishLoading);
            if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
            if (instructButton != null) instructButton.onClick.RemoveAllListeners();
            if (closeInstructButton != null) closeInstructButton.onClick.RemoveAllListeners();
            m_LoadingTimer?.Dispose();
        }

        private void Update()
        {
            if (m_LoadingDone || m_LoadingTimer == null || !m_LoadingTimer.IsRunning)
            {
                return;
            }

            m_LoadingTimer.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            if (loadingProgressFill != null)
            {
                float progress = 1f - Mathf.Clamp01(m_LoadingTimer.CurrentTime / LoadingDurationSeconds);
                loadingProgressFill.fillAmount = progress;
            }

            if (m_LoadingTimer.IsFinished)
            {
                FinishLoading();
            }
        }

        public void FinishLoading()
        {
            if (m_LoadingDone)
            {
                return;
            }

            m_LoadingDone = true;
            m_LoadingTimer.Stop();
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (homePanel != null) homePanel.SetActive(true);
        }

        public void HideAll()
        {
            m_LoadingDone = true;
            m_LoadingTimer?.Stop();
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (homePanel != null) homePanel.SetActive(false);
            if (instructPopup != null) instructPopup.SetActive(false);
        }

        public void ShowHome()
        {
            m_LoadingDone = true;
            m_LoadingTimer?.Stop();
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (instructPopup != null) instructPopup.SetActive(false);
            if (homePanel != null) homePanel.SetActive(true);
        }

        private void OnPlayClicked()
        {
            HideAll();
            LevelSelectView levelSelect = FindAnyObjectByType<LevelSelectView>(FindObjectsInactive.Include);
            if (levelSelect != null)
            {
                levelSelect.Show();
            }
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            if (evt.Current == LevelPhase.IntroCutscene ||
                evt.Current == LevelPhase.Playing ||
                evt.Current == LevelPhase.Frenzy ||
                evt.Current == LevelPhase.Paused)
            {
                HideAll();
            }
        }

        private void SetInstructVisible(bool visible)
        {
            if (instructPopup != null)
            {
                instructPopup.SetActive(visible);
            }
        }
    }
}
