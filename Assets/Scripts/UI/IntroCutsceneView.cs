using He.Core.Events;
using He.Core.Patterns;
using He.Core.Timers;
using Ottershi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Plays the 15-second 4-beat intro cutscene and transitions into Level 1 on finish or skip.
    /// </summary>
    public sealed class IntroCutsceneView : MonoBehaviour
    {
        public const float TotalDurationSeconds = 15f;

        private static readonly string[] s_SecondLabels =
        {
            "0s", "1s", "2s", "3s", "4s", "5s", "6s", "7s",
            "8s", "9s", "10s", "11s", "12s", "13s", "14s", "15s"
        };

        private static readonly string[] s_SceneTitles =
        {
            "1. Ký Ức Tiệm Sushi Hoàng Kim",
            "2. Âm Mưu Của VulpesCorp",
            "3. Momi Xuất Hiện",
            "4. Lời Thề Của Otty"
        };

        private static readonly string[] s_SceneDialogues =
        {
            "\"Otty à, sushi ngon không chỉ ở cá tươi, mà ở tấm lòng tỉ mỉ của người làm bếp...\"",
            "\"Tiệm ăn rách nát này sắp tiêu rồi! Chuột Bạo, mau vào 'dọn dẹp' nốt cho ta!\"",
            "\"Cố lên Otty! Tớ sẽ hỗ trợ cậu dọn sạch bọn chúng!\"",
            "\"Tớ nhất định sẽ bảo vệ tiệm ăn của Ông! Bắt đầu làm việc thôi!\""
        };

        private static readonly Color[] s_SceneColors =
        {
            ColorSushiPalette.WarmTaupe,
            ColorSushiPalette.SlateGray,
            ColorSushiPalette.DarkTeal,
            ColorSushiPalette.VibrantOrange
        };

        [Header("Hierarchy")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image backdropImage;
        [SerializeField] private Image illustrationImage;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private Text sceneTitleText;
        [SerializeField] private Text dialogueText;
        [SerializeField] private Text timerText;
        [SerializeField] private Button skipButton;

        [Header("Scene Art Slots (0..3)")]
        [SerializeField] private Sprite[] sceneSprites = new Sprite[4];

        private CountdownTimer m_Timer;
        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private bool m_IsPlaying;
        private bool m_Completed;
        private int m_LastSceneIndex = -1;
        private int m_LastRemainingSeconds = -1;

        public int CurrentSceneIndex => m_LastSceneIndex;

        private void Awake()
        {
            m_Timer = new CountdownTimer(TotalDurationSeconds, useUnscaledTime: true, autoRegister: false);
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnLevelPhaseChanged);
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(CompleteCutscene);
            }
        }

        private void OnEnable()
        {
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            SyncWithCurrentPhase();
        }

        private void OnDisable()
        {
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            m_IsPlaying = false;
            m_Timer?.Pause();
        }

        private void OnDestroy()
        {
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(CompleteCutscene);
            }

            m_Timer?.Dispose();
        }

        private void Update()
        {
            if (!m_IsPlaying || m_Completed)
            {
                return;
            }

            m_Timer.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));

            float elapsed = TotalDurationSeconds - m_Timer.CurrentTime;
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = Mathf.Clamp01(elapsed / TotalDurationSeconds);
            }

            int sceneIndex = GetSceneIndexForElapsed(elapsed);
            if (sceneIndex != m_LastSceneIndex)
            {
                ApplyScene(sceneIndex);
            }

            int remainingSeconds = Mathf.Clamp(Mathf.CeilToInt(m_Timer.CurrentTime), 0, 15);
            if (remainingSeconds != m_LastRemainingSeconds)
            {
                m_LastRemainingSeconds = remainingSeconds;
                if (timerText != null)
                {
                    timerText.text = s_SecondLabels[remainingSeconds];
                }
            }

            if (m_Timer.IsFinished)
            {
                CompleteCutscene();
            }
        }

        public void BeginCutscene()
        {
            m_Completed = false;
            m_IsPlaying = true;
            m_LastSceneIndex = -1;
            m_LastRemainingSeconds = -1;
            m_Timer.Reset(TotalDurationSeconds);
            m_Timer.Start();

            SetPanelVisible(true);
            ApplyScene(0);

            if (timerText != null)
            {
                m_LastRemainingSeconds = 15;
                timerText.text = s_SecondLabels[15];
            }

            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = 0f;
            }
        }

        public void CompleteCutscene()
        {
            if (m_Completed)
            {
                return;
            }

            m_Completed = true;
            m_IsPlaying = false;
            m_Timer.Stop();
            SetPanelVisible(false);

            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.CompleteIntroCutscene();
            }
        }

        private void OnLevelPhaseChanged(LevelPhaseChangedEvent evt)
        {
            if (evt.Current == LevelPhase.IntroCutscene)
            {
                BeginCutscene();
            }
            else
            {
                m_IsPlaying = false;
                m_Timer.Pause();
                SetPanelVisible(false);
            }
        }

        private void SyncWithCurrentPhase()
        {
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                if (game.CurrentPhase == LevelPhase.IntroCutscene)
                {
                    BeginCutscene();
                    return;
                }
            }

            SetPanelVisible(false);
        }

        private static int GetSceneIndexForElapsed(float elapsed)
        {
            if (elapsed < 4f) return 0;
            if (elapsed < 8f) return 1;
            if (elapsed < 12f) return 2;
            return 3;
        }

        private void ApplyScene(int index)
        {
            m_LastSceneIndex = index;

            if (backdropImage != null)
            {
                bool hasCustomFrame = backdropImage.sprite != null && backdropImage.sprite.name != "SharedWhiteSprite";
                backdropImage.color = hasCustomFrame ? Color.white : s_SceneColors[index];
            }

            if (sceneTitleText != null)
            {
                sceneTitleText.text = s_SceneTitles[index];
            }

            if (dialogueText != null)
            {
                dialogueText.text = s_SceneDialogues[index];
            }

            if (illustrationImage != null)
            {
                Sprite s = sceneSprites != null && index < sceneSprites.Length ? sceneSprites[index] : null;
                illustrationImage.sprite = s;
                illustrationImage.color = s != null ? Color.white : Color.Lerp(s_SceneColors[index], Color.white, 0.25f);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot.activeSelf != visible)
            {
                panelRoot.SetActive(visible);
            }
        }
    }
}
