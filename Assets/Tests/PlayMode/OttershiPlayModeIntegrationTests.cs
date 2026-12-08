using System.Collections;
using He.Core.Events;
using He.Core.Patterns;
using NUnit.Framework;
using Ottershi.Core;
using Ottershi.Gameplay.Conveyor;
using Ottershi.Gameplay.Meta;
using Ottershi.Gameplay.Orders;
using Ottershi.Gameplay.Plates;
using Ottershi.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ottershi.Tests.PlayMode
{
    public sealed class OttershiPlayModeIntegrationTests
    {
        [UnityTest]
        public IEnumerator SampleScene_IntroCutsceneToGameplayToResult_And_OttyExpressionsAndPoolReset()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            IntroCutsceneView intro = Object.FindAnyObjectByType<IntroCutsceneView>(FindObjectsInactive.Include);
            GameplayHudView hud = Object.FindAnyObjectByType<GameplayHudView>(FindObjectsInactive.Include);
            OttyCharacterView otty = Object.FindAnyObjectByType<OttyCharacterView>(FindObjectsInactive.Include);
            ResultPopup resultPopup = Object.FindAnyObjectByType<ResultPopup>(FindObjectsInactive.Include);
            ScoreHygieneTracker tracker = Object.FindAnyObjectByType<ScoreHygieneTracker>(FindObjectsInactive.Include);
            ConveyorManager conveyor = Object.FindAnyObjectByType<ConveyorManager>(FindObjectsInactive.Include);

            Assert.NotNull(gm);
            Assert.NotNull(intro);
            Assert.NotNull(hud);
            Assert.NotNull(otty);
            Assert.NotNull(resultPopup);
            Assert.NotNull(tracker);
            Assert.NotNull(conveyor);

            // 1. Start Level 1 -> IntroCutscene (15s 4-scene)
            gm.PlayIntroOnLevel1 = true;
            gm.StartLevel(1);
            yield return null;
            Assert.AreEqual(LevelPhase.IntroCutscene, gm.CurrentPhase);
            Assert.AreEqual(0, intro.CurrentSceneIndex);

            // 2. Complete/Skip Intro -> Playing
            gm.CompleteIntroCutscene();
            yield return null;
            Assert.AreEqual(LevelPhase.Playing, gm.CurrentPhase);

            // 3. Verify PlateSpawner + PlateController pool reset
            PlateSpawner spawner = conveyor.Spawner;
            Assert.NotNull(spawner);
            PlateController pooled = spawner.SpawnPlate(0, DishType.SalmonNigiri, StarTier.TwoStar, DefectCategory.A, DefectClass.C1, false, false, 0.25f);
            pooled.SetMagnifierHighlight(true);
            pooled.SetInFog(true);
            spawner.ReleasePlate(pooled);
            Assert.IsFalse(pooled.IsMagnifierHighlighted);
            Assert.IsFalse(pooled.IsInFog);
            Assert.AreEqual(DefectCategory.None, pooled.DefectCategory);

            // 4. Verify Otty 6 expressions + 4 secondary skins react to EventBus
            Assert.AreEqual(OttyExpression.Neutral, otty.CurrentExpression);
            EventBus<HygieneChangedEvent>.Raise(new HygieneChangedEvent(100, 500, -10));
            Assert.AreEqual(OttyExpression.Sweating, otty.CurrentExpression);

            EventBus<OrderCompletedEvent>.Raise(new OrderCompletedEvent(0, 1, StarTier.OneStar, 100, 10, false, false, false, false, 1));
            Assert.AreEqual(OttyExpression.Happy, otty.CurrentExpression);

            EventBus<ComboChangedEvent>.Raise(new ComboChangedEvent(30, 1.3f, true, 30));
            Assert.AreEqual(OttyExpression.Excited, otty.CurrentExpression);

            EventBus<LaneDirectionWarningEvent>.Raise(new LaneDirectionWarningEvent(0, false, 1f));
            Assert.AreEqual(OttyExpression.Surprised, otty.CurrentExpression);

            EventBus<BombExplodedEvent>.Raise(new BombExplodedEvent(0, 200, 50));
            Assert.AreEqual(OttyExpression.Crying, otty.CurrentExpression);

            foreach (OttySkinId skin in new[] { OttySkinId.Banana, OttySkinId.RainbowUnicorn, OttySkinId.GrayUnicorn, OttySkinId.PastryChef })
            {
                EventBus<OttySkinChangedEvent>.Raise(new OttySkinChangedEvent(skin));
                Assert.AreEqual(skin, otty.CurrentSkin);
            }

            // 5. Finish Level -> Result
            tracker.ForceFinishLevel();
            yield return null;
            Assert.AreEqual(LevelPhase.Result, gm.CurrentPhase);
        }

        [UnityTest]
        public IEnumerator FullUiMockupFlow_HomeToInstructToHud_PauseResumeRestartMenu_ResultWinLose_SoundBinBoosters_And_DragMergeTrash()
        {
            AudioListener.pause = false;
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            HomeScreenView home = Object.FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include);
            LevelSelectView levelSelect = Object.FindAnyObjectByType<LevelSelectView>(FindObjectsInactive.Include);
            IntroCutsceneView intro = Object.FindAnyObjectByType<IntroCutsceneView>(FindObjectsInactive.Include);
            GameplayHudView hud = Object.FindAnyObjectByType<GameplayHudView>(FindObjectsInactive.Include);
            PausePopup pausePopup = Object.FindAnyObjectByType<PausePopup>(FindObjectsInactive.Include);
            ResultPopup resultPopup = Object.FindAnyObjectByType<ResultPopup>(FindObjectsInactive.Include);
            PlateInputHandler input = Object.FindAnyObjectByType<PlateInputHandler>(FindObjectsInactive.Include);
            OrderTableMergeController mergeCtrl = Object.FindAnyObjectByType<OrderTableMergeController>(FindObjectsInactive.Include);
            OrderBoardController boardCtrl = Object.FindAnyObjectByType<OrderBoardController>(FindObjectsInactive.Include);
            ScoreHygieneTracker tracker = Object.FindAnyObjectByType<ScoreHygieneTracker>(FindObjectsInactive.Include);
            BoosterShopAndRuntime shop = Object.FindAnyObjectByType<BoosterShopAndRuntime>(FindObjectsInactive.Include);
            ConveyorManager conveyor = Object.FindAnyObjectByType<ConveyorManager>(FindObjectsInactive.Include);
            OttyCharacterView otty = Object.FindAnyObjectByType<OttyCharacterView>(FindObjectsInactive.Include);

            Assert.NotNull(home);
            Assert.NotNull(levelSelect);

            // 1. Loading -> Homepage -> Instructions -> Let's Cook -> LevelSelect
            Transform loadingPanel = home.transform.Find("LoadingPanel");
            Transform homePanel = home.transform.Find("HomePanel");
            Transform instructPopup = home.transform.Find("InstructPopup");
            Assert.IsTrue(loadingPanel.gameObject.activeSelf, "LoadingPanel should start active");

            loadingPanel.Find("SafeArea/SkipLoadingBtn").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(loadingPanel.gameObject.activeSelf);
            Assert.IsTrue(homePanel.gameObject.activeSelf, "HomePanel should appear after loading");
            yield return null;
            CapturePortrait1080x1920("01_home.png");

            homePanel.Find("SafeArea/MenuStack/InstructionsButton").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(instructPopup.gameObject.activeSelf, "InstructPopup should open");
            yield return null;
            CapturePortrait1080x1920("02_instruct.png");

            instructPopup.Find("SafeArea/CloseInstructButton").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(instructPopup.gameObject.activeSelf, "InstructPopup should close");

            homePanel.Find("SafeArea/MenuStack/LetsCookButton").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(homePanel.gameObject.activeSelf, "HomePanel should hide on Let's Cook");
            Assert.IsTrue(levelSelect.transform.Find("LevelSelectPanel").gameObject.activeSelf);

            // Verify Wood-Menu BackHomeBtn -> HomePanel -> LetsCookButton & Tab switching (30 Màn / Booster / Skin Otty)
            Transform woodBoard = levelSelect.transform.Find("LevelSelectPanel/SafeArea/WoodBoard");
            Assert.NotNull(woodBoard, "LevelSelectView must contain Japanese WoodBoard frame");
            woodBoard.Find("InnerTray/BottomCtaStack/BackHomeBtn").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(homePanel.gameObject.activeSelf, "BackHomeBtn should return to HomePanel");
            homePanel.Find("SafeArea/MenuStack/LetsCookButton").GetComponent<Button>().onClick.Invoke();

            Button shopTabBtn = woodBoard.Find("TabRow/ShopTabBtn").GetComponent<Button>();
            Button skinsTabBtn = woodBoard.Find("TabRow/SkinsTabBtn").GetComponent<Button>();
            Button levelsTabBtn = woodBoard.Find("TabRow/LevelsTabBtn").GetComponent<Button>();
            shopTabBtn.onClick.Invoke();
            Assert.AreEqual("ButtonGoldCta", shopTabBtn.image.sprite.name, "Active tab must display honey-gold sprite");
            Assert.AreEqual("CardCreamLight", levelsTabBtn.image.sprite.name, "Inactive tab must display cream card sprite");
            yield return null;
            CapturePortrait1080x1920("03_level_select_shop.png");

            skinsTabBtn.onClick.Invoke();
            yield return null;
            CapturePortrait1080x1920("04_level_select_skins.png");

            levelsTabBtn.onClick.Invoke();
            Assert.AreEqual("ButtonGoldCta", levelsTabBtn.image.sprite.name);
            yield return null;
            CapturePortrait1080x1920("05_level_select_levels.png");

            // 2. Click Level 1 inside ScrollRect -> IntroCutscene Skip -> Gameplay HUD
            gm.PlayIntroOnLevel1 = true;
            woodBoard.Find("InnerTray/LevelsTabPanel/Viewport/Content/LevelBtn_1").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(LevelPhase.IntroCutscene, gm.CurrentPhase);
            CapturePortrait1080x1920("06_intro_cutscene.png");
            intro.transform.Find("IntroPanel/SafeArea/SkipButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(LevelPhase.Playing, gm.CurrentPhase);

            // 3. Sound Toggle, TrashBin 4 visual states, and Otty sprite swap
            Button soundBtn = hud.transform.Find("GameplayHudPanel/TopHeader/SoundToggleButton").GetComponent<Button>();
            Assert.IsFalse(hud.IsSoundMuted);
            soundBtn.onClick.Invoke();
            Assert.IsTrue(hud.IsSoundMuted);
            Assert.IsTrue(AudioListener.pause);
            soundBtn.onClick.Invoke();
            Assert.IsFalse(hud.IsSoundMuted);
            Assert.IsFalse(AudioListener.pause);

            Image trashImg = hud.transform.Find("GameplayHudPanel/BottomCounter/TrashBinDropArea").GetComponent<Image>();
            hud.SetTrashBinState(BinVisualState.Closed);
            Sprite sClosed = trashImg.sprite;
            hud.SetTrashBinState(BinVisualState.Open);
            Sprite sOpen = trashImg.sprite;
            hud.SetTrashBinState(BinVisualState.OpenHover);
            Sprite sHover = trashImg.sprite;
            hud.SetTrashBinState(BinVisualState.Full);
            Sprite sFull = trashImg.sprite;
            Assert.NotNull(sClosed);
            Assert.AreNotSame(sClosed, sOpen);
            Assert.AreNotSame(sOpen, sHover);
            Assert.AreNotSame(sClosed, sFull);

            Image ottyPortrait = otty.transform.Find("Portrait").GetComponent<Image>();
            Sprite neutralSprite = ottyPortrait.sprite;
            EventBus<OrderCompletedEvent>.Raise(new OrderCompletedEvent(0, 1, StarTier.OneStar, 100, 10, false, false, false, false, 1));
            Sprite happySprite = ottyPortrait.sprite;
            EventBus<BombExplodedEvent>.Raise(new BombExplodedEvent(0, 100, 50));
            Sprite sweatSprite = ottyPortrait.sprite;
            Assert.AreNotSame(neutralSprite, happySprite, "Otty Neutral vs Happy should use distinct mockup sprites");
            Assert.AreNotSame(happySprite, sweatSprite, "Otty Happy vs Crying/Sweating should use distinct mockup sprites");

            // 4. Live Drag/Drop onto TrashBin, SwipeMiss (-50 Hygiene), and Merge 2★ -> 3★ on Level 23
            gm.StartLevel(23, skipIntro: true);
            yield return null;
            boardCtrl.Model.SetCustomOrder(new OrderItemSpec(DishType.SalmonNigiri, StarTier.ThreeStar));
            mergeCtrl.ClearAllSlots();

            int hygStart = tracker.Model.CurrentHygiene;
            PlateController missPlate = conveyor.Spawner.SpawnPlate(0, DishType.TunaNigiri, StarTier.OneStar, DefectCategory.A, DefectClass.C1, false, false, 0.5f);
            input.HandleDropResult(missPlate, overTrashBin: false, overOrderTable: false);
            Assert.AreEqual(hygStart - 50, tracker.Model.CurrentHygiene, "SwipeMiss must deduct 50 Hygiene");

            PlateController trashPlate = conveyor.Spawner.SpawnPlate(0, DishType.TunaNigiri, StarTier.OneStar, DefectCategory.B, DefectClass.C2, false, false, 0.5f);
            Assert.IsTrue(input.HandleDropResult(trashPlate, overTrashBin: true, overOrderTable: false));

            for (int m = 0; m < 3; m++)
            {
                PlateController p = conveyor.Spawner.SpawnPlate(m, DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.5f);
                Assert.IsTrue(input.HandleDropResult(p, overTrashBin: false, overOrderTable: true));
                if (m == 0) Assert.AreEqual(StarTier.OneStar, mergeCtrl.GetSlot(0).StarTier);
                if (m == 1) Assert.AreEqual(StarTier.TwoStar, mergeCtrl.GetSlot(0).StarTier);
            }
            Assert.AreEqual(1, tracker.Model.CompletedOrders, "3rd merged Salmon plate should auto-fulfill 3-star order");

            // 5. Booster button activation via HUD
            shop.Model.AddCurrency(0, 1000);
            shop.TryBuyBooster(BoosterType.Magnifier);
            yield return null;
            conveyor.Spawner.SpawnPlate(0, DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.30f);
            conveyor.Spawner.SpawnPlate(1, DishType.TunaNigiri, StarTier.OneStar, DefectCategory.A, DefectClass.C2, false, false, 0.55f);
            conveyor.Spawner.SpawnPlate(2, DishType.EbiNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.72f);
            PlateController mergePreview = conveyor.Spawner.SpawnPlate(0, DishType.TamagoNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.40f);
            input.HandleDropResult(mergePreview, overTrashBin: false, overOrderTable: true);

            Button magBtn = hud.transform.Find("GameplayHudPanel/BottomCounter/BoosterBar/Booster_0").GetComponent<Button>();
            magBtn.onClick.Invoke();
            Assert.IsTrue(conveyor.IsMagnifierActive);
            yield return null;
            CapturePortrait1080x1920("07_gameplay_hud.png");

            // 6. Pause -> Resume -> Restart -> Menu transitions & Result Win vs Lose popups
            Button pauseBtn = hud.transform.Find("GameplayHudPanel/TopHeader/PauseButton").GetComponent<Button>();
            pauseBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(LevelPhase.Paused, gm.CurrentPhase);
            Assert.IsTrue(pausePopup.transform.Find("PausePanel").gameObject.activeSelf);
            CapturePortrait1080x1920("08_pause_popup.png");

            pausePopup.transform.Find("PausePanel/SafeArea/PauseCard/ResumeButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(LevelPhase.Playing, gm.CurrentPhase);

            pauseBtn.onClick.Invoke();
            yield return null;
            pausePopup.transform.Find("PausePanel/SafeArea/PauseCard/RestartButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(LevelPhase.Playing, gm.CurrentPhase);

            // Result Lose vs Win visual swap
            EventBus<LevelEndedEvent>.Raise(new LevelEndedEvent(23, false, 0, 200, 75f, 300, 0));
            yield return null;
            Transform resPanel = resultPopup.transform.Find("ResultPanel");
            Assert.IsTrue(resPanel.gameObject.activeSelf);
            Assert.AreEqual("End - Lose", resPanel.GetComponent<Image>().sprite.name);
            Assert.IsTrue(resPanel.Find("SafeArea/ResultCard/KeepTryingBanner").gameObject.activeSelf);
            Assert.IsFalse(resPanel.Find("SafeArea/ResultCard/StarsRow/Star_0").gameObject.activeSelf, "Stars must hide on Lose so KeepTryingBanner never overlaps");
            CapturePortrait1080x1920("09_result_lose.png");

            EventBus<LevelEndedEvent>.Raise(new LevelEndedEvent(23, true, 3, 7500, 98.5f, 490, 90));
            yield return null;
            Assert.AreEqual("End - Win", resPanel.GetComponent<Image>().sprite.name);
            Assert.IsFalse(resPanel.Find("SafeArea/ResultCard/KeepTryingBanner").gameObject.activeSelf);
            Assert.IsTrue(resPanel.Find("SafeArea/ResultCard/StarsRow/Star_0").gameObject.activeSelf);
            CapturePortrait1080x1920("10_result_win.png");

            resPanel.Find("SafeArea/ResultCard/ButtonsRow/LevelSelectButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(levelSelect.transform.Find("LevelSelectPanel").gameObject.activeSelf);
        }

        private static void CapturePortrait1080x1920(string fileName)
        {
            string outDir = System.Environment.GetEnvironmentVariable("OTTERSHI_CAPTURE_DIR");
            if (string.IsNullOrEmpty(outDir) || !System.IO.Directory.Exists(outDir))
            {
                return;
            }

            Camera cam = Camera.main;
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (cam == null || canvas == null)
            {
                return;
            }

            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                Canvas.ForceUpdateCanvases();

                // Verify every active UI Text rect stays within its parent RectTransform bounds
                var parentCorners = new Vector3[4];
                var childCorners = new Vector3[4];
                foreach (Text txt in canvas.GetComponentsInChildren<Text>(includeInactive: false))
                {
                    if (txt.rectTransform.parent is RectTransform parentRt)
                    {
                        parentRt.GetWorldCorners(parentCorners);
                        txt.rectTransform.GetWorldCorners(childCorners);
                        Assert.GreaterOrEqual(childCorners[0].x, parentCorners[0].x - 1f, $"Text '{txt.name}' overflows left of '{parentRt.name}'");
                        Assert.GreaterOrEqual(childCorners[0].y, parentCorners[0].y - 1f, $"Text '{txt.name}' overflows bottom of '{parentRt.name}'");
                        Assert.LessOrEqual(childCorners[2].x, parentCorners[2].x + 1f, $"Text '{txt.name}' overflows right of '{parentRt.name}'");
                        Assert.LessOrEqual(childCorners[2].y, parentCorners[2].y + 1f, $"Text '{txt.name}' overflows top of '{parentRt.name}'");
                    }
                }

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = prevActive;
                cam.targetTexture = prevTarget;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                Canvas.ForceUpdateCanvases();
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }
        }
    }
}
