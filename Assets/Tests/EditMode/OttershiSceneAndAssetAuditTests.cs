using System.IO;
using He.Core.Audio;
using NUnit.Framework;
using Ottershi.Core;
using Ottershi.Data;
using Ottershi.Gameplay.Conveyor;
using Ottershi.Gameplay.Meta;
using Ottershi.Gameplay.Orders;
using Ottershi.Gameplay.Plates;
using Ottershi.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ottershi.Tests.EditMode
{
    [TestFixture]
    public sealed class OttershiSceneAndAssetAuditTests
    {
        [Test]
        public void Manifest_IncludesHeCoreInTestables()
        {
            string manifestPath = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            Assert.IsTrue(File.Exists(manifestPath), "Packages/manifest.json missing");
            string json = File.ReadAllText(manifestPath);
            StringAssert.Contains("\"testables\"", json);
            StringAssert.Contains("\"com.he.core\"", json);
        }

        [Test]
        public void ColorSushiPalette_MatchesExactSevenFigmaHexValues()
        {
            Assert.AreEqual("006B7B", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.DarkTeal));
            Assert.AreEqual("5A656B", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.SlateGray));
            Assert.AreEqual("CDCBBE", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.WarmTaupe));
            Assert.AreEqual("00B6CC", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.BrightTurquoise));
            Assert.AreEqual("FAB68F", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.PalePeach));
            Assert.AreEqual("F06A26", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.VibrantOrange));
            Assert.AreEqual("752317", ColorUtility.ToHtmlStringRGB(ColorSushiPalette.DeepMaroon));
        }

        [Test]
        public void Assets_AllCatalogsAnd30LevelsGeneratedWithValidSprites()
        {
            var sushiCatalog = AssetDatabase.LoadAssetAtPath<SushiCatalogSO>("Assets/Data/SushiCatalog.asset");
            Assert.NotNull(sushiCatalog, "Assets/Data/SushiCatalog.asset missing");
            Assert.AreEqual(11, sushiCatalog.Dishes.Count);
            Assert.NotNull(sushiCatalog.GetPlateSprite(), "Plate sprite missing on SushiCatalog");

            for (int i = 0; i < sushiCatalog.Dishes.Count; i++)
            {
                SushiDishSO dish = sushiCatalog.Dishes[i];
                Assert.NotNull(dish);
                Assert.NotNull(dish.GoodSprite, $"GoodSprite missing on {dish.DishType}");
                Assert.NotNull(dish.DefectSprite, $"DefectSprite missing on {dish.DishType}");
                Assert.GreaterOrEqual(dish.GoodSprite.rect.width, 200f, $"GoodSprite slice too small on {dish.DishType}");
                Assert.GreaterOrEqual(dish.GoodSprite.rect.height, 200f, $"GoodSprite slice too small on {dish.DishType}");
                Assert.GreaterOrEqual(dish.DefectSprite.rect.width, 200f, $"DefectSprite slice too small on {dish.DishType}");
                Assert.GreaterOrEqual(dish.DefectSprite.rect.height, 200f, $"DefectSprite slice too small on {dish.DishType}");
            }

            var defectCatalog = AssetDatabase.LoadAssetAtPath<DefectCatalogSO>("Assets/Data/DefectCatalog.asset");
            Assert.NotNull(defectCatalog, "Assets/Data/DefectCatalog.asset missing");
            Assert.AreEqual(15, defectCatalog.Defects.Count, "Expected 5 categories (A..E) x 3 classes (C1..C3)");

            var boosterConfig = AssetDatabase.LoadAssetAtPath<BoosterConfigSO>("Assets/Data/BoosterConfig.asset");
            Assert.NotNull(boosterConfig, "Assets/Data/BoosterConfig.asset missing");

            var skinConfig = AssetDatabase.LoadAssetAtPath<OttySkinConfigSO>("Assets/Data/OttySkinConfig.asset");
            Assert.NotNull(skinConfig, "Assets/Data/OttySkinConfig.asset missing");
            Assert.AreEqual(5, skinConfig.Skins.Count, "Expected DefaultChef + 4 secondary Otty skins");

            var levelDb = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>("Assets/Data/LevelDatabase.asset");
            Assert.NotNull(levelDb, "Assets/Data/LevelDatabase.asset missing");
            Assert.AreEqual(30, levelDb.Count);

            Assert.AreEqual(BossId.Mei, levelDb.GetLevel(17).Boss);
            Assert.AreEqual(BossId.Ryu, levelDb.GetLevel(25).Boss);
            Assert.AreEqual(BossId.Vulpes, levelDb.GetLevel(30).Boss);
            Assert.GreaterOrEqual(levelDb.GetLevel(30).RequiredAccuracyPercent, 98f);
        }

        [Test]
        public void Prefabs_ZeroMissingScripts()
        {
            string[] expectedPrefabs =
            {
                "Assets/Prefabs/PlatePrefab.prefab",
                "Assets/Prefabs/ConveyorLanePrefab.prefab",
                "Assets/Prefabs/AudioManagerPrefab.prefab"
            };

            foreach (string path in expectedPrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.NotNull(prefab, $"Missing prefab at {path}");
                int missing = CountMissingScriptsRecursive(prefab);
                Assert.AreEqual(0, missing, $"Found {missing} missing script(s) on {path}");
            }
        }

        [Test]
        public void SampleScene_ZeroMissingScriptsAndAllSystemsWired()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            int missing = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                missing += CountMissingScriptsRecursive(root);
            }

            Assert.AreEqual(0, missing, "SampleScene contains missing scripts");

            var gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            Assert.NotNull(gm);
            var gmSo = new SerializedObject(gm);
            Assert.NotNull(gmSo.FindProperty("levelDatabase").objectReferenceValue, "GameManager.levelDatabase is not assigned in SampleScene");
            Assert.NotNull(gmSo.FindProperty("sushiCatalog").objectReferenceValue, "GameManager.sushiCatalog is not assigned in SampleScene");
            Assert.NotNull(gmSo.FindProperty("defectCatalog").objectReferenceValue, "GameManager.defectCatalog is not assigned in SampleScene");
            Assert.NotNull(gmSo.FindProperty("boosterConfig").objectReferenceValue, "GameManager.boosterConfig is not assigned in SampleScene");
            Assert.NotNull(gmSo.FindProperty("ottySkinConfig").objectReferenceValue, "GameManager.ottySkinConfig is not assigned in SampleScene");
            Assert.NotNull(Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<AudioCueBridge>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<ConveyorManager>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<PlateSpawner>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<PlateInputHandler>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<OrderBoardController>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<OrderTableMergeController>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<ScoreHygieneTracker>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<BoosterShopAndRuntime>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<BossEncounterController>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<OttershiSaveController>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<IntroCutsceneView>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<GameplayHudView>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<OttyCharacterView>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<LevelSelectView>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<PausePopup>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<ResultPopup>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include));
            Assert.NotNull(Object.FindAnyObjectByType<InputSystemUIInputModule>(FindObjectsInactive.Include));
        }

        [Test]
        public void MockupSpritesAndSampleSceneUi_NoNullSprites_NineSliced_And_CleanRaycasts()
        {
            string[] dirs = { "Assets/mockup", "Assets/Art/Sprites", "Assets/Art/GeneratedUI" };
            foreach (string dir in dirs)
            {
                string[] pngs = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories);
                Assert.Greater(pngs.Length, 0, $"Expected PNGs in {dir}");
                foreach (string rawPath in pngs)
                {
                    string assetPath = rawPath.Replace('\\', '/');
                    var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    Assert.NotNull(ti, $"Missing TextureImporter at {assetPath}");
                    Assert.AreEqual(TextureImporterType.Sprite, ti.textureType, $"{assetPath} is not Sprite (2D and UI)");
                }
            }

            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            var scaler = Object.FindAnyObjectByType<CanvasScaler>(FindObjectsInactive.Include);
            Assert.NotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1080f, 1920f), scaler.referenceResolution);

            foreach (Image img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                Assert.NotNull(img.sprite, $"Null Sprite on UI Image '{img.gameObject.name}'");
            }

            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                Assert.NotNull(sr.sprite, $"Null Sprite on SpriteRenderer '{sr.gameObject.name}'");
            }

            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            Assert.Greater(allTexts.Length, 20, "Expected UI Text labels in SampleScene");
            foreach (Text txt in allTexts)
            {
                Assert.NotNull(txt.font, $"Null Font on UI Text '{txt.gameObject.name}'");
                Assert.IsTrue(txt.resizeTextForBestFit, $"Auto Size (resizeTextForBestFit) must be enabled on '{txt.gameObject.name}'");
                Assert.AreEqual(VerticalWrapMode.Truncate, txt.verticalOverflow, $"Vertical overflow must be Truncate on '{txt.gameObject.name}'");
                Assert.IsFalse(txt.raycastTarget, $"Text '{txt.gameObject.name}' must not block raycasts");
            }

            SafeAreaFitter[] safeFitters = Object.FindObjectsByType<SafeAreaFitter>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(safeFitters.Length, 6, "Expected SafeAreaFitter across HUD and secondary screens");

            var home = Object.FindAnyObjectByType<HomeScreenView>(FindObjectsInactive.Include);
            var homeSo = new SerializedObject(home);
            Assert.NotNull(homeSo.FindProperty("loadingPanel").objectReferenceValue);
            Assert.NotNull(homeSo.FindProperty("homePanel").objectReferenceValue);
            Assert.NotNull(homeSo.FindProperty("instructPopup").objectReferenceValue);
            Assert.NotNull(homeSo.FindProperty("playButton").objectReferenceValue);
            Assert.NotNull(homeSo.FindProperty("instructButton").objectReferenceValue);
            Assert.NotNull(homeSo.FindProperty("closeInstructButton").objectReferenceValue);

            var hud = Object.FindAnyObjectByType<GameplayHudView>(FindObjectsInactive.Include);
            var hudSo = new SerializedObject(hud);
            Assert.NotNull(hudSo.FindProperty("soundToggleButton").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("soundIconImage").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("hygieneHeartIcon").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("binCloseSprite").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("binOpenSprite").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("binOpenHoverSprite").objectReferenceValue);
            Assert.NotNull(hudSo.FindProperty("binFullSprite").objectReferenceValue);

            var counterImg = hudSo.FindProperty("counterSurface").objectReferenceValue as Image;
            var boardImg = hudSo.FindProperty("orderBoardTabletImage").objectReferenceValue as Image;
            var binImg = hudSo.FindProperty("trashBinImage").objectReferenceValue as Image;
            Assert.IsFalse(counterImg.raycastTarget, "BottomCounter must not block raycasts");
            Assert.IsFalse(boardImg.raycastTarget, "OrderBoardTablet must not block raycasts");
            Assert.IsFalse(binImg.raycastTarget, "TrashBinDropArea Image must not block raycasts");

            var levelSelect = Object.FindAnyObjectByType<LevelSelectView>(FindObjectsInactive.Include);
            var lsSo = new SerializedObject(levelSelect);
            Assert.NotNull(lsSo.FindProperty("activeTabSprite").objectReferenceValue);
            Assert.NotNull(lsSo.FindProperty("inactiveTabSprite").objectReferenceValue);
            Assert.NotNull(lsSo.FindProperty("startChallengeButton").objectReferenceValue);
            Assert.NotNull(lsSo.FindProperty("backHomeButton").objectReferenceValue);
            ScrollRect[] scrolls = levelSelect.GetComponentsInChildren<ScrollRect>(includeInactive: true);
            Assert.AreEqual(3, scrolls.Length, "LevelSelectView must use ScrollRect across Levels, Shop, and Skins tabs");
            Text lsTitle = levelSelect.transform.Find("LevelSelectPanel/SafeArea/WoodBoard/TitleBanner/Title")?.GetComponent<Text>();
            Assert.NotNull(lsTitle);
            StringAssert.Contains("OTTERSHI: SUSHI EMERGENCY", lsTitle.text);

            var result = Object.FindAnyObjectByType<ResultPopup>(FindObjectsInactive.Include);
            var resSo = new SerializedObject(result);
            Assert.AreNotSame(
                resSo.FindProperty("resultBackdropImage").objectReferenceValue,
                resSo.FindProperty("headerBannerImage").objectReferenceValue,
                "ResultPopup backdrop and header banner must be separate Images");
            Assert.NotNull(resSo.FindProperty("winBackdropSprite").objectReferenceValue);
            Assert.NotNull(resSo.FindProperty("loseBackdropSprite").objectReferenceValue);
            Assert.NotNull(resSo.FindProperty("keepTryingBanner").objectReferenceValue);
        }

        private static int CountMissingScriptsRecursive(GameObject go)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            foreach (Transform child in go.transform)
            {
                count += CountMissingScriptsRecursive(child.gameObject);
            }

            return count;
        }
    }
}
