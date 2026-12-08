using System;
using He.Core.Events;
using He.Core.Patterns;
using Ottershi.Core;
using Ottershi.Gameplay.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Ottershi.UI
{
    /// <summary>
    /// Level Select (1..30 grid with stars & locks), Booster Shop (4 boosters + StarterPack +
    /// SurvivalBundle + Dynamic Pricing tag), and Otty Skin selector (DefaultChef + 4 skins).
    /// </summary>
    public sealed class LevelSelectView : MonoBehaviour
    {
        public const int LevelCount = 30;

        private static readonly string[] s_BoosterLabels =
        {
            "Kính Lúp (5s)",
            "Đảo Chiều (3s)",
            "Đóng Băng (5s)",
            "Otter Chef (Dọn Sạch)"
        };

        private static readonly int[] s_DefaultBoosterPrices = { 120, 280, 320, 550 };

        private static readonly string[] s_SkinLabels =
        {
            "Otty Bếp Trưởng",
            "Otty Chuối Vàng",
            "Otty Kỳ Lân Cầu Vồng",
            "Otty Kỳ Lân Xám",
            "Otty Bánh Ngọt"
        };

        private static readonly int[] s_DefaultSkinCosts = { 0, 400, 800, 600, 1000 };

        private static readonly Color s_EspressoBrown = new Color(0.290f, 0.145f, 0.067f, 1f);
        private static readonly Color s_MutedBrown = new Color(0.490f, 0.392f, 0.314f, 1f);
        private static readonly Color s_StarAmber = new Color(0.76f, 0.39f, 0.02f, 1f);

        [Header("Root & Navigation")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject levelsTabPanel;
        [SerializeField] private GameObject shopTabPanel;
        [SerializeField] private GameObject skinsTabPanel;
        [SerializeField] private Button levelsTabButton;
        [SerializeField] private Button shopTabButton;
        [SerializeField] private Button skinsTabButton;
        [SerializeField] private Text crabCoinsHeaderText;
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private Button startChallengeButton;
        [SerializeField] private Button backHomeButton;

        [Header("30-Level List")]
        [SerializeField] private Button[] levelButtons = new Button[LevelCount];
        [SerializeField] private Text[] levelLabels = new Text[LevelCount];
        [SerializeField] private Text[] levelStarLabels = new Text[LevelCount];

        [Header("Booster Shop")]
        [SerializeField] private Button[] buyBoosterButtons = new Button[4];
        [SerializeField] private Text[] boosterPriceTexts = new Text[4];
        [SerializeField] private Button starterPackButton;
        [SerializeField] private Text starterPackText;
        [SerializeField] private Button survivalBundleButton;
        [SerializeField] private Text survivalBundleText;
        [SerializeField] private GameObject dynamicPricingTag;
        [SerializeField] private Text dynamicPricingText;

        [Header("Otty Skin Selector")]
        [SerializeField] private Button[] skinButtons = new Button[5];
        [SerializeField] private Text[] skinStatusTexts = new Text[5];

        private BoosterShopAndRuntime m_Shop;
        private OttershiSaveController m_SaveController;
        private int m_ActiveTabIndex;

        private EventBinding<LevelPhaseChangedEvent> m_PhaseBinding;
        private EventBinding<LevelEndedEvent> m_EndedBinding;
        private EventBinding<CurrencyChangedEvent> m_CurrencyBinding;
        private EventBinding<OttySkinChangedEvent> m_SkinBinding;

        private void Awake()
        {
            m_PhaseBinding = new EventBinding<LevelPhaseChangedEvent>(OnPhaseChanged);
            m_EndedBinding = new EventBinding<LevelEndedEvent>(_ => RefreshAll());
            m_CurrencyBinding = new EventBinding<CurrencyChangedEvent>(_ => RefreshAll());
            m_SkinBinding = new EventBinding<OttySkinChangedEvent>(_ => RefreshSkins());

            if (levelsTabButton != null) levelsTabButton.onClick.AddListener(() => ShowTab(0));
            if (shopTabButton != null) shopTabButton.onClick.AddListener(() => ShowTab(1));
            if (skinsTabButton != null) skinsTabButton.onClick.AddListener(() => ShowTab(2));
            if (startChallengeButton != null) startChallengeButton.onClick.AddListener(OnStartChallengeClicked);
            if (backHomeButton != null) backHomeButton.onClick.AddListener(OnBackHomeClicked);

            WireLevelButtons();
            WireShopButtons();
            WireSkinButtons();
        }

        private void OnEnable()
        {
            EventBus<LevelPhaseChangedEvent>.Register(m_PhaseBinding);
            EventBus<LevelEndedEvent>.Register(m_EndedBinding);
            EventBus<CurrencyChangedEvent>.Register(m_CurrencyBinding);
            EventBus<OttySkinChangedEvent>.Register(m_SkinBinding);

            ResolveMetaTargets();
            ShowTab(0);
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus<LevelPhaseChangedEvent>.Deregister(m_PhaseBinding);
            EventBus<LevelEndedEvent>.Deregister(m_EndedBinding);
            EventBus<CurrencyChangedEvent>.Deregister(m_CurrencyBinding);
            EventBus<OttySkinChangedEvent>.Deregister(m_SkinBinding);
        }

        private void OnDestroy()
        {
            if (levelsTabButton != null) levelsTabButton.onClick.RemoveAllListeners();
            if (shopTabButton != null) shopTabButton.onClick.RemoveAllListeners();
            if (skinsTabButton != null) skinsTabButton.onClick.RemoveAllListeners();
            if (startChallengeButton != null) startChallengeButton.onClick.RemoveAllListeners();
            if (backHomeButton != null) backHomeButton.onClick.RemoveAllListeners();
            if (starterPackButton != null) starterPackButton.onClick.RemoveAllListeners();
            if (survivalBundleButton != null) survivalBundleButton.onClick.RemoveAllListeners();

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    if (levelButtons[i] != null) levelButtons[i].onClick.RemoveAllListeners();
                }
            }

            if (buyBoosterButtons != null)
            {
                for (int i = 0; i < buyBoosterButtons.Length; i++)
                {
                    if (buyBoosterButtons[i] != null) buyBoosterButtons[i].onClick.RemoveAllListeners();
                }
            }

            if (skinButtons != null)
            {
                for (int i = 0; i < skinButtons.Length; i++)
                {
                    if (skinButtons[i] != null) skinButtons[i].onClick.RemoveAllListeners();
                }
            }
        }

        public void Show()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            ResolveMetaTargets();
            RefreshAll();
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void ShowTab(int tabIndex)
        {
            m_ActiveTabIndex = Mathf.Clamp(tabIndex, 0, 2);
            if (levelsTabPanel != null) levelsTabPanel.SetActive(m_ActiveTabIndex == 0);
            if (shopTabPanel != null) shopTabPanel.SetActive(m_ActiveTabIndex == 1);
            if (skinsTabPanel != null) skinsTabPanel.SetActive(m_ActiveTabIndex == 2);

            ApplyTabVisual(levelsTabButton, m_ActiveTabIndex == 0);
            ApplyTabVisual(shopTabButton, m_ActiveTabIndex == 1);
            ApplyTabVisual(skinsTabButton, m_ActiveTabIndex == 2);
            RefreshAll();
        }

        public void RefreshAll()
        {
            ResolveMetaTargets();
            RefreshHeader();
            RefreshLevelGrid();
            RefreshShop();
            RefreshSkins();
        }

        private void ApplyTabVisual(Button tabButton, bool isActive)
        {
            if (tabButton == null || tabButton.image == null)
            {
                return;
            }

            Sprite target = isActive ? activeTabSprite : inactiveTabSprite;
            if (target != null)
            {
                tabButton.image.sprite = target;
                tabButton.image.color = Color.white;
                tabButton.image.type = target.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
        }

        private void WireLevelButtons()
        {
            if (levelButtons == null) return;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (levelButtons[i] == null) continue;
                int levelNum = i + 1;
                levelButtons[i].onClick.AddListener(() => OnLevelClicked(levelNum));
            }
        }

        private void WireShopButtons()
        {
            if (buyBoosterButtons != null)
            {
                for (int i = 0; i < buyBoosterButtons.Length; i++)
                {
                    if (buyBoosterButtons[i] == null) continue;
                    BoosterType type = (BoosterType)i;
                    buyBoosterButtons[i].onClick.AddListener(() => OnBuyBoosterClicked(type));
                }
            }

            if (starterPackButton != null)
            {
                starterPackButton.onClick.AddListener(() => OnBuyBundleClicked(BoosterBundleType.StarterPack));
            }

            if (survivalBundleButton != null)
            {
                survivalBundleButton.onClick.AddListener(() => OnBuyBundleClicked(BoosterBundleType.SurvivalBundle));
            }
        }

        private void WireSkinButtons()
        {
            if (skinButtons == null) return;
            for (int i = 0; i < skinButtons.Length; i++)
            {
                if (skinButtons[i] == null) continue;
                OttySkinId skinId = (OttySkinId)i;
                skinButtons[i].onClick.AddListener(() => OnSkinClicked(skinId));
            }
        }

        private void OnLevelClicked(int levelNumber)
        {
            Hide();
            if (ServiceLocator.Global != null && ServiceLocator.Global.TryGet(out IGameController game))
            {
                game.StartLevel(levelNumber);
            }
        }

        private void OnStartChallengeClicked()
        {
            ResolveMetaTargets();
            OnLevelClicked(QueryHighestUnlockedLevel());
        }

        private void OnBackHomeClicked()
        {
            Hide();
            HomeScreenView home = FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include);
            if (home != null)
            {
                home.ShowHome();
            }
        }

        private void OnBuyBoosterClicked(BoosterType type)
        {
            ResolveMetaTargets();
            m_Shop?.TryBuyBooster(type);
            RefreshAll();
        }

        private void OnBuyBundleClicked(BoosterBundleType bundle)
        {
            ResolveMetaTargets();
            m_Shop?.TryBuyBundle(bundle);
            RefreshAll();
        }

        private void OnSkinClicked(OttySkinId skinId)
        {
            ResolveMetaTargets();
            m_Shop?.TryUnlockAndEquipSkin(skinId);
            RefreshAll();
        }

        private void OnPhaseChanged(LevelPhaseChangedEvent evt)
        {
            if (evt.Current == LevelPhase.Playing ||
                evt.Current == LevelPhase.Frenzy ||
                evt.Current == LevelPhase.IntroCutscene)
            {
                Hide();
            }
        }

        private void RefreshHeader()
        {
            int coins = QueryCrabCoins();
            if (crabCoinsHeaderText != null)
            {
                string section = m_ActiveTabIndex == 1 ? "CỬA HÀNG" : (m_ActiveTabIndex == 2 ? "SKIN OTTY" : "CHỌN MÀN");
                crabCoinsHeaderText.text = $"{section}  •  {coins} ĐỒNG CUA";
            }
        }

        private static string BuildLevelTitle(int levelNum)
        {
            if (levelNum == 17) return "Màn 17 – Boss Mei";
            if (levelNum == 25) return "Màn 25 – Boss Ryu";
            if (levelNum == 30) return "Màn 30 – Boss Vulpes";
            if (levelNum <= 4) return $"Màn {levelNum} – Tập Sự Giữ Đĩa";
            if (levelNum <= 8) return $"Màn {levelNum} – Đơn Hàng Cơ Bản";
            if (levelNum <= 16) return $"Màn {levelNum} – Bàn Ghép Sushi";
            if (levelNum <= 24) return $"Màn {levelNum} – Băng Chuyền Cao Tốc";
            return $"Màn {levelNum} – Ca Trực Khẩn Cấp";
        }

        private void RefreshLevelGrid()
        {
            int highestUnlocked = QueryHighestUnlockedLevel();
            for (int i = 0; i < LevelCount; i++)
            {
                int levelNum = i + 1;
                bool unlocked = levelNum <= highestUnlocked;
                int stars = QueryLevelStars(levelNum);
                bool isBoss = levelNum == 17 || levelNum == 25 || levelNum == 30;

                if (levelButtons != null && i < levelButtons.Length && levelButtons[i] != null)
                {
                    levelButtons[i].interactable = unlocked;
                    if (levelButtons[i].image != null)
                    {
                        bool hasCustomFrame = levelButtons[i].image.sprite != null &&
                                              levelButtons[i].image.sprite.name != "SharedWhiteSprite";
                        if (hasCustomFrame)
                        {
                            levelButtons[i].image.color = !unlocked
                                ? new Color(0.92f, 0.88f, 0.80f, 0.88f)
                                : (isBoss ? new Color(1f, 0.90f, 0.82f, 1f) : Color.white);
                        }
                        else
                        {
                            levelButtons[i].image.color = !unlocked
                                ? ColorSushiPalette.SlateGray
                                : (isBoss ? ColorSushiPalette.DeepMaroon : ColorSushiPalette.DarkTeal);
                        }
                    }
                }

                if (levelLabels != null && i < levelLabels.Length && levelLabels[i] != null)
                {
                    levelLabels[i].text = BuildLevelTitle(levelNum);
                    levelLabels[i].color = !unlocked
                        ? s_MutedBrown
                        : (isBoss ? ColorSushiPalette.DeepMaroon : s_EspressoBrown);
                }

                if (levelStarLabels != null && i < levelStarLabels.Length && levelStarLabels[i] != null)
                {
                    levelStarLabels[i].text = unlocked ? FormatStars(stars) : "Khóa";
                    levelStarLabels[i].color = unlocked ? s_StarAmber : s_MutedBrown;
                }
            }
        }

        private void RefreshShop()
        {
            bool dynamicActive = m_Shop != null && m_Shop.IsDynamicPricingActive();
            if (dynamicPricingTag != null)
            {
                dynamicPricingTag.SetActive(dynamicActive);
            }

            if (dynamicPricingText != null)
            {
                dynamicPricingText.text = dynamicActive ? "+10% Giá Từ Lượt 4/Ngày" : "Giá Chuẩn 3 Lượt Đầu/Ngày";
            }

            for (int i = 0; i < 4; i++)
            {
                BoosterType type = (BoosterType)i;
                int price = m_Shop != null ? m_Shop.GetCurrentBoosterPrice(type) : s_DefaultBoosterPrices[i];
                if (boosterPriceTexts != null && i < boosterPriceTexts.Length && boosterPriceTexts[i] != null)
                {
                    boosterPriceTexts[i].text = $"{s_BoosterLabels[i]} – {price} Đồng Cua";
                }
            }

            if (starterPackText != null)
            {
                int price = m_Shop != null ? m_Shop.GetBundlePrice(BoosterBundleType.StarterPack) : 736;
                starterPackText.text = $"Gói Khởi Đầu (3 Lúp + 2 Đảo) – {price} Đồng Cua";
            }

            if (survivalBundleText != null)
            {
                int price = m_Shop != null ? m_Shop.GetBundlePrice(BoosterBundleType.SurvivalBundle) : 1660;
                survivalBundleText.text = $"Gói Sinh Tồn (2 Đảo + 2 Otty) – {price} Đồng Cua";
            }
        }

        private void RefreshSkins()
        {
            OttySkinId selected = m_Shop != null ? m_Shop.SelectedSkin : OttySkinId.DefaultChef;
            for (int i = 0; i < 5; i++)
            {
                OttySkinId skinId = (OttySkinId)i;
                bool unlocked = m_Shop != null ? m_Shop.IsSkinUnlocked(skinId) : i == 0;
                bool isEquipped = skinId == selected;

                if (skinButtons != null && i < skinButtons.Length && skinButtons[i] != null && skinButtons[i].image != null)
                {
                    if (activeTabSprite != null && inactiveTabSprite != null)
                    {
                        Sprite target = isEquipped ? activeTabSprite : inactiveTabSprite;
                        skinButtons[i].image.sprite = target;
                        skinButtons[i].image.type = target.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                        skinButtons[i].image.color = unlocked || isEquipped
                            ? Color.white
                            : new Color(0.93f, 0.89f, 0.82f, 0.90f);
                    }
                    else
                    {
                        bool hasCustomFrame = skinButtons[i].image.sprite != null &&
                                              skinButtons[i].image.sprite.name != "SharedWhiteSprite";
                        if (hasCustomFrame)
                        {
                            skinButtons[i].image.color = isEquipped
                                ? new Color(1f, 0.91f, 0.72f, 1f)
                                : (unlocked ? Color.white : new Color(0.92f, 0.88f, 0.80f, 0.90f));
                        }
                        else
                        {
                            skinButtons[i].image.color = isEquipped
                                ? ColorSushiPalette.VibrantOrange
                                : (unlocked ? ColorSushiPalette.BrightTurquoise : ColorSushiPalette.SlateGray);
                        }
                    }
                }

                if (skinStatusTexts != null && i < skinStatusTexts.Length && skinStatusTexts[i] != null)
                {
                    int price = m_Shop != null ? m_Shop.GetSkinPrice(skinId) : s_DefaultSkinCosts[i];
                    skinStatusTexts[i].text = isEquipped
                        ? $"{s_SkinLabels[i]} – Đang Dùng"
                        : (unlocked ? $"{s_SkinLabels[i]} – Trang Bị" : $"{s_SkinLabels[i]} – {price} Đồng Cua");
                    skinStatusTexts[i].color = unlocked || isEquipped ? s_EspressoBrown : s_MutedBrown;
                }
            }
        }

        private static string FormatStars(int stars)
        {
            return stars switch
            {
                1 => "★☆☆",
                2 => "★★☆",
                3 => "★★★",
                _ => "☆☆☆"
            };
        }

        private void ResolveMetaTargets()
        {
            if (ServiceLocator.HasGlobal)
            {
                if (m_Shop == null) ServiceLocator.Global.TryGet(out m_Shop);
                if (m_SaveController == null) ServiceLocator.Global.TryGet(out m_SaveController);
            }

            if (m_Shop == null) m_Shop = FindAnyObjectByType<BoosterShopAndRuntime>(FindObjectsInactive.Include);
            if (m_SaveController == null) m_SaveController = FindAnyObjectByType<OttershiSaveController>(FindObjectsInactive.Include);
        }

        private int QueryHighestUnlockedLevel()
        {
            OttershiSaveData save = m_SaveController != null ? m_SaveController.SaveData : null;
            return save != null ? Mathf.Clamp(save.HighestUnlockedLevel, 1, LevelCount) : 1;
        }

        private int QueryLevelStars(int levelNumber)
        {
            OttershiSaveData save = m_SaveController != null ? m_SaveController.SaveData : null;
            if (save?.Stars != null && save.Stars.Length > 0)
            {
                int idx = Mathf.Clamp(levelNumber - 1, 0, save.Stars.Length - 1);
                return Mathf.Clamp(save.Stars[idx], 0, 3);
            }

            return 0;
        }

        private int QueryCrabCoins()
        {
            if (m_Shop != null)
            {
                return Mathf.Max(0, m_Shop.CrabCoins);
            }

            OttershiSaveData save = m_SaveController != null ? m_SaveController.SaveData : null;
            return save != null ? Mathf.Max(0, save.TotalCrabCoins) : 0;
        }
    }
}
