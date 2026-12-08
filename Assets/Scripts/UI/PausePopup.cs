using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Pause overlay controlling Resume, Restart Level, and Return to Level Select.
    /// </summary>
    public sealed class PausePopup : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text levelTitleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button levelSelectButton;

        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private int m_LastLevelNumber = -1;

        private void Awake()
        {
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(OnResumeClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClicked);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
            }
        }

        private void OnEnable()
        {
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            SyncVisibility();
        }

        private void OnDisable()
        {
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
            if (restartButton != null) restartButton.onClick.RemoveListener(OnRestartClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(OnLevelSelectClicked);
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            bool show = evt.Current == LevelPhase.Paused;
            if (show && evt.LevelNumber != m_LastLevelNumber)
            {
                m_LastLevelNumber = evt.LevelNumber;
                if (levelTitleText != null)
                {
                    levelTitleText.text = $"TẠM DỪNG - MÀN {evt.LevelNumber}";
                }
            }

            SetVisible(show);
        }

        private void SyncVisibility()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                bool show = game.CurrentPhase == LevelPhase.Paused;
                if (show && game.CurrentLevelNumber != m_LastLevelNumber)
                {
                    m_LastLevelNumber = game.CurrentLevelNumber;
                    if (levelTitleText != null)
                    {
                        levelTitleText.text = $"TẠM DỪNG - MÀN {game.CurrentLevelNumber}";
                    }
                }

                SetVisible(show);
                return;
            }

            SetVisible(false);
        }

        private static void OnResumeClicked()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.ResumeGame();
            }
        }

        private static void OnRestartClicked()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                int level = Mathf.Max(1, game.CurrentLevelNumber);
                game.StartLevel(level);
            }
        }

        private static void OnLevelSelectClicked()
        {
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
