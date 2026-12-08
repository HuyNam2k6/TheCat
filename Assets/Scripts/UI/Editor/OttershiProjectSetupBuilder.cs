#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using He.Core.Audio;
using Ottershi.Core;
using Ottershi.Data;
using Ottershi.Gameplay.Conveyor;
using Ottershi.Gameplay.Meta;
using Ottershi.Gameplay.Orders;
using Ottershi.Gameplay.Plates;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ottershi.UI.Editor
{
    /// <summary>
    /// Idempotently generates all Ottershi ScriptableObjects (Assets/Data/),
    /// Prefabs (Assets/Prefabs/), and wires the playable SampleScene (Assets/Scenes/SampleScene.unity).
    /// </summary>
    public static class OttershiProjectSetupBuilder
    {
        private const string DataRoot = "Assets/Data";
        private const string DishesFolder = "Assets/Data/Dishes";
        private const string DefectsFolder = "Assets/Data/Defects";
        private const string LevelsFolder = "Assets/Data/Levels";
        private const string PrefabsRoot = "Assets/Prefabs";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        private const string GoodSpritesDir = "Assets/Art/Sprites/shushingon";
        private const string DefectSpritesDir = "Assets/Art/Sprites/shushimoc";
        private const string PlateSpritesDir = "Assets/Art/Sprites/Plate";
        private const string GuestSpritesDir = "Assets/Art/Sprites/Guest";
        private const string TrashSpritesDir = "Assets/Art/Sprites/Thungrac";
        private const string OrderFramePath = "Assets/Art/Sprites/KhungOrder/Vector 20.png";
        private const string MockupDir = "Assets/mockup";
        private const string GeneratedUiDir = "Assets/Art/GeneratedUI";
        private const string UiFontPath = "Assets/Art/Fonts/OttershiUiBold.ttf";
        private const string WhiteSpritePath = "Assets/Prefabs/SharedWhiteSprite.png";

        // Japanese Wooden Menu Board palette (matching Docs/References/ui_reference_wood_menu.jpg)
        private static readonly Color EspressoBrown = new Color(0.290f, 0.145f, 0.067f, 1f); // #4A2511
        private static readonly Color BorderBrown = new Color(0.353f, 0.176f, 0.086f, 1f);   // #5A2D16
        private static readonly Color LipDarkBrown = new Color(0.235f, 0.110f, 0.051f, 1f);  // #3C1C0D
        private static readonly Color StarAmber = new Color(0.78f, 0.40f, 0.02f, 1f);

        private struct WoodUiSprites
        {
            public Sprite WoodBoard;
            public Sprite TrayCream;
            public Sprite CardCream;
            public Sprite ButtonGold;
            public Sprite ButtonPeach;
            public Sprite SubHeaderWood;
            public Sprite PlayTriangle;
            public Sprite HangingHole;
        }

        private static Font s_DefaultFont;

        [MenuItem("Ottershi/Build All Project Assets & Scene")]
        public static void BuildAll()
        {
            BuildDataAssetsOnly();
            BuildPrefabsAndSceneOnly();
            Debug.Log("[OttershiProjectSetupBuilder] BuildAll completed cleanly.");
        }

        [MenuItem("Ottershi/1. Build Data Assets Only")]
        public static void BuildDataAssetsOnly()
        {
            EnsureDirectories();
            EnsureWhiteSpriteAsset();
            ConfigureMockupSprites();

            AssetDatabase.StartAssetEditing();
            try
            {
                BuildSushiAssets();
                BuildDefectAssets();
                BuildBoosterConfigAsset();
                BuildSkinConfigAsset();
                BuildLevelAssets();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OttershiProjectSetupBuilder] BuildDataAssetsOnly completed cleanly.");
        }

        [MenuItem("Ottershi/2. Build Prefabs & Scene Only")]
        public static void BuildPrefabsAndSceneOnly()
        {
            EnsureDirectories();
            Sprite whiteSprite = EnsureWhiteSpriteAsset();
            ConfigureMockupSprites();
            EnsureUiFontImported();
            WoodUiSprites woodUi = EnsureGeneratedWoodUiSprites();

            var sushiCatalog = AssetDatabase.LoadAssetAtPath<SushiCatalogSO>($"{DataRoot}/SushiCatalog.asset") ?? BuildSushiAssets();
            var defectCatalog = AssetDatabase.LoadAssetAtPath<DefectCatalogSO>($"{DataRoot}/DefectCatalog.asset") ?? BuildDefectAssets();
            var boosterConfig = AssetDatabase.LoadAssetAtPath<BoosterConfigSO>($"{DataRoot}/BoosterConfig.asset") ?? BuildBoosterConfigAsset();
            var skinConfig = AssetDatabase.LoadAssetAtPath<OttySkinConfigSO>($"{DataRoot}/OttySkinConfig.asset") ?? BuildSkinConfigAsset();
            var levelDatabase = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>($"{DataRoot}/LevelDatabase.asset") ?? BuildLevelAssets();

            var platePrefab = BuildPlatePrefab(whiteSprite, sushiCatalog.GetPlateSprite());
            var lanePrefab = BuildConveyorLanePrefab(whiteSprite);
            var audioPrefab = BuildAudioManagerPrefab();

            AssetDatabase.SaveAssets();

            BuildSampleScene(
                sushiCatalog,
                defectCatalog,
                boosterConfig,
                skinConfig,
                levelDatabase,
                platePrefab,
                lanePrefab,
                audioPrefab,
                whiteSprite,
                woodUi);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OttershiProjectSetupBuilder] BuildPrefabsAndSceneOnly completed cleanly.");
        }

        private static void EnsureDirectories()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder(DataRoot, "Dishes");
            EnsureFolder(DataRoot, "Defects");
            EnsureFolder(DataRoot, "Levels");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Art");
            EnsureFolder("Assets/Art", "GeneratedUI");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static Sprite EnsureWhiteSpriteAsset()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            if (existing != null)
            {
                return existing;
            }

            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var pixels = new Color32[16 * 16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), WhiteSpritePath);
            File.WriteAllBytes(diskPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(WhiteSpritePath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(WhiteSpritePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 16f;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
        }

        private static SushiCatalogSO BuildSushiAssets()
        {
            Dictionary<string, Sprite> goodSprites = LoadSpriteMap(GoodSpritesDir);
            Dictionary<string, Sprite> defectSprites = LoadSpriteMap(DefectSpritesDir);
            Sprite plateSprite = LoadFirstSpriteInFolder(PlateSpritesDir);

            var dishAssets = new List<SushiDishSO>(SushiCatalogSO.DefaultMappings.Length);
            foreach (SushiCatalogSO.DishSpriteMapping map in SushiCatalogSO.DefaultMappings)
            {
                string assetPath = $"{DishesFolder}/Dish_{map.DishType}.asset";
                var dishSO = LoadOrCreateAsset<SushiDishSO>(assetPath);
                Sprite good = ResolveSpriteByName(goodSprites, map.GoodSpriteFile);
                Sprite defect = ResolveSpriteByName(defectSprites, map.DefectSpriteFile);

                dishSO.Initialize(
                    map.DishType,
                    map.DisplayName,
                    map.BaseGold,
                    map.IsGoldenSpecial,
                    map.MinimumStarTier,
                    good,
                    defect,
                    plateSprite);

                EditorUtility.SetDirty(dishSO);
                dishAssets.Add(dishSO);
            }

            var catalog = LoadOrCreateAsset<SushiCatalogSO>($"{DataRoot}/SushiCatalog.asset");
            catalog.SetDefaultPlateSprite(plateSprite);
            catalog.SetDishes(dishAssets);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static DefectCatalogSO BuildDefectAssets()
        {
            var defectAssets = new List<DefectSO>(DefectCatalogSO.DefaultDefinitions.Length);
            foreach (DefectCatalogSO.DefectDefinition def in DefectCatalogSO.DefaultDefinitions)
            {
                string assetPath = $"{DefectsFolder}/Defect_{def.Id}.asset";
                var defectSO = LoadOrCreateAsset<DefectSO>(assetPath);
                defectSO.Initialize(
                    def.Category,
                    def.Class,
                    def.Id,
                    def.Title,
                    def.Description,
                    def.MinLevel,
                    def.HygienePenalty,
                    def.GoldPenalty,
                    def.BreaksCombo,
                    def.IsBomb,
                    def.BombFuseSeconds);
                EditorUtility.SetDirty(defectSO);
                defectAssets.Add(defectSO);
            }

            var catalog = LoadOrCreateAsset<DefectCatalogSO>($"{DataRoot}/DefectCatalog.asset");
            catalog.SetDefects(defectAssets);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static BoosterConfigSO BuildBoosterConfigAsset()
        {
            var config = LoadOrCreateAsset<BoosterConfigSO>($"{DataRoot}/BoosterConfig.asset");
            config.PopulateRuntimeDefaults();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static OttySkinConfigSO BuildSkinConfigAsset()
        {
            var config = LoadOrCreateAsset<OttySkinConfigSO>($"{DataRoot}/OttySkinConfig.asset");
            config.PopulateRuntimeDefaults();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static LevelDatabaseSO BuildLevelAssets()
        {
            var levels = new LevelConfigSO[LevelPresetGenerator.TotalLevels];
            for (int i = 0; i < LevelPresetGenerator.TotalLevels; i++)
            {
                int lv = i + 1;
                string assetPath = $"{LevelsFolder}/Level_{lv:D2}.asset";
                var levelSO = LoadOrCreateAsset<LevelConfigSO>(assetPath);
                LevelPresetGenerator.PopulateLevel(levelSO, lv);
                EditorUtility.SetDirty(levelSO);
                levels[i] = levelSO;
            }

            var db = LoadOrCreateAsset<LevelDatabaseSO>($"{DataRoot}/LevelDatabase.asset");
            db.SetLevels(levels);
            EditorUtility.SetDirty(db);
            return db;
        }

        private static GameObject BuildPlatePrefab(Sprite whiteSprite, Sprite plateSprite)
        {
            var root = new GameObject("PlatePrefab");
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.68f;

            var plateGo = new GameObject("PlateVisual");
            plateGo.transform.SetParent(root.transform, false);
            var plateRenderer = plateGo.AddComponent<SpriteRenderer>();
            plateRenderer.sprite = plateSprite != null ? plateSprite : whiteSprite;
            plateRenderer.sortingOrder = 10;
            if (plateSprite != null && plateSprite.bounds.size.x > 0.001f)
            {
                float s = PlateController.TargetPlateWorldWidth / plateSprite.bounds.size.x;
                plateGo.transform.localScale = new Vector3(s, s, 1f);
            }

            var dishGo = new GameObject("DishVisual");
            dishGo.transform.SetParent(root.transform, false);
            dishGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            var dishRenderer = dishGo.AddComponent<SpriteRenderer>();
            dishRenderer.sprite = whiteSprite;
            dishRenderer.sortingOrder = 11;

            var magGo = new GameObject("MagnifierBorder");
            magGo.transform.SetParent(root.transform, false);
            magGo.transform.localScale = new Vector3(1.52f, 1.05f, 1f);
            var magRenderer = magGo.AddComponent<SpriteRenderer>();
            magRenderer.sprite = whiteSprite;
            magRenderer.color = ColorSushiPalette.DeepMaroon;
            magRenderer.sortingOrder = 9;
            magRenderer.enabled = false;
            magGo.SetActive(false);

            var ledGo = new GameObject("BombLED");
            ledGo.transform.SetParent(root.transform, false);
            ledGo.transform.localPosition = new Vector3(0.52f, 0.38f, 0f);
            ledGo.transform.localScale = new Vector3(0.26f, 0.26f, 1f);
            var ledRenderer = ledGo.AddComponent<SpriteRenderer>();
            ledRenderer.sprite = whiteSprite;
            ledRenderer.color = ColorSushiPalette.DeepMaroon;
            ledRenderer.sortingOrder = 12;
            ledRenderer.enabled = false;
            ledGo.SetActive(false);

            var controller = root.AddComponent<PlateController>();
            var so = new SerializedObject(controller);
            so.FindProperty("plateRenderer").objectReferenceValue = plateRenderer;
            so.FindProperty("dishRenderer").objectReferenceValue = dishRenderer;
            so.FindProperty("magnifierOutlineRenderer").objectReferenceValue = magRenderer;
            so.FindProperty("bombLedRenderer").objectReferenceValue = ledRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabsRoot}/PlatePrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildConveyorLanePrefab(Sprite whiteSprite)
        {
            var root = new GameObject("ConveyorLanePrefab");

            var trackVisual = new GameObject("TrackVisual");
            trackVisual.transform.SetParent(root.transform, false);
            trackVisual.transform.localScale = new Vector3(6.8f, 1.05f, 1f);
            var trackSr = trackVisual.AddComponent<SpriteRenderer>();
            trackSr.sprite = whiteSprite;
            trackSr.color = ColorSushiPalette.SlateGray;
            trackSr.sortingOrder = 0;

            var startPt = new GameObject("StartPoint");
            startPt.transform.SetParent(root.transform, false);
            startPt.transform.localPosition = new Vector3(-3.15f, 0f, 0f);

            var endPt = new GameObject("EndPoint");
            endPt.transform.SetParent(root.transform, false);
            endPt.transform.localPosition = new Vector3(3.15f, 0f, 0f);

            var warningGo = new GameObject("WarningIndicator");
            warningGo.transform.SetParent(root.transform, false);
            warningGo.transform.localScale = new Vector3(6.85f, 0.16f, 1f);
            warningGo.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            var warningSr = warningGo.AddComponent<SpriteRenderer>();
            warningSr.sprite = whiteSprite;
            warningSr.color = ColorSushiPalette.VibrantOrange;
            warningSr.sortingOrder = 5;
            warningGo.SetActive(false);

            var fogGo = new GameObject("FogZoneVisual");
            fogGo.transform.SetParent(root.transform, false);
            fogGo.transform.localScale = new Vector3(2.1f, 1.1f, 1f);
            var fogSr = fogGo.AddComponent<SpriteRenderer>();
            fogSr.sprite = whiteSprite;
            fogSr.color = new Color(0.82f, 0.86f, 0.88f, 0.55f);
            fogSr.sortingOrder = 15;
            fogGo.SetActive(false);

            var lane = root.AddComponent<ConveyorLane>();
            var so = new SerializedObject(lane);
            so.FindProperty("startPoint").objectReferenceValue = startPt.transform;
            so.FindProperty("endPoint").objectReferenceValue = endPt.transform;
            so.FindProperty("warningIndicator").objectReferenceValue = warningGo;
            so.FindProperty("fogZoneVisual").objectReferenceValue = fogGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabsRoot}/ConveyorLanePrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildAudioManagerPrefab()
        {
            var emitterRoot = new GameObject("SoundEmitterPrefab", typeof(AudioSource), typeof(SoundEmitter));
            string emitterPath = $"{PrefabsRoot}/SoundEmitterPrefab.prefab";
            GameObject savedEmitter = PrefabUtility.SaveAsPrefabAsset(emitterRoot, emitterPath);
            UnityEngine.Object.DestroyImmediate(emitterRoot);

            var root = new GameObject("AudioManagerPrefab");
            var audioMgr = root.AddComponent<AudioManager>();
            var so = new SerializedObject(audioMgr);
            so.FindProperty("emitterPrefab").objectReferenceValue = savedEmitter.GetComponent<SoundEmitter>();
            so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<AudioCueBridge>();

            string path = $"{PrefabsRoot}/AudioManagerPrefab.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildSampleScene(
            SushiCatalogSO sushiCatalog,
            DefectCatalogSO defectCatalog,
            BoosterConfigSO boosterConfig,
            OttySkinConfigSO skinConfig,
            LevelDatabaseSO levelDatabase,
            GameObject platePrefab,
            GameObject lanePrefab,
            GameObject audioPrefab,
            Sprite whiteSprite,
            WoodUiSprites woodUi)
        {
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera mainCam = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.TryGetComponent(out Camera cam) && go.CompareTag("MainCamera"))
                {
                    mainCam = cam;
                    continue;
                }

                if (go.name == "Global Light 2D" && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) == 0)
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(go);
            }

            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCam = camGo.AddComponent<Camera>();
                mainCam.orthographic = true;
                mainCam.orthographicSize = 5f;
                camGo.AddComponent<AudioListener>();
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }

            mainCam.backgroundColor = ColorSushiPalette.DarkTeal;

            // EventSystem (InputSystemUIInputModule)
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            // Managers
            var managersRoot = new GameObject("Managers");

            var gmGo = new GameObject("GameManager");
            gmGo.transform.SetParent(managersRoot.transform, false);
            var gameManager = gmGo.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("levelDatabase").objectReferenceValue = levelDatabase;
            gmSo.FindProperty("sushiCatalog").objectReferenceValue = sushiCatalog;
            gmSo.FindProperty("defectCatalog").objectReferenceValue = defectCatalog;
            gmSo.FindProperty("boosterConfig").objectReferenceValue = boosterConfig;
            gmSo.FindProperty("ottySkinConfig").objectReferenceValue = skinConfig;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            var audioInst = (GameObject)PrefabUtility.InstantiatePrefab(audioPrefab);
            audioInst.name = "AudioManager";
            audioInst.transform.SetParent(managersRoot.transform, false);

            var scoreGo = new GameObject("ScoreHygieneTracker");
            scoreGo.transform.SetParent(managersRoot.transform, false);
            var scoreTracker = scoreGo.AddComponent<ScoreHygieneTracker>();

            var boosterGo = new GameObject("BoosterShopAndRuntime");
            boosterGo.transform.SetParent(managersRoot.transform, false);
            boosterGo.AddComponent<BoosterShopAndRuntime>();

            var bossGo = new GameObject("BossEncounterController");
            bossGo.transform.SetParent(managersRoot.transform, false);
            bossGo.AddComponent<BossEncounterController>();

            var saveGo = new GameObject("OttershiSaveController");
            saveGo.transform.SetParent(managersRoot.transform, false);
            saveGo.AddComponent<OttershiSaveController>();

            // Gameplay
            var gameplayRoot = new GameObject("Gameplay");

            var spawnerGo = new GameObject("PlateSpawner");
            spawnerGo.transform.SetParent(gameplayRoot.transform, false);
            var plateContainer = new GameObject("ActivePlates");
            plateContainer.transform.SetParent(gameplayRoot.transform, false);
            var spawner = spawnerGo.AddComponent<PlateSpawner>();
            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("platePrefab").objectReferenceValue = platePrefab.GetComponent<PlateController>();
            spawnerSo.FindProperty("plateContainer").objectReferenceValue = plateContainer.transform;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            var conveyorGo = new GameObject("ConveyorManager");
            conveyorGo.transform.SetParent(gameplayRoot.transform, false);

            var woodCounterBg = new GameObject("KaitenWoodBackdrop");
            woodCounterBg.transform.SetParent(conveyorGo.transform, false);
            woodCounterBg.transform.localPosition = new Vector3(0f, -0.20f, 0.5f);
            woodCounterBg.transform.localScale = new Vector3(7.2f, 4.4f, 1f);
            var woodSr = woodCounterBg.AddComponent<SpriteRenderer>();
            woodSr.sprite = whiteSprite;
            woodSr.color = new Color(0.92f, 0.77f, 0.58f, 1f); // warm Japanese wood counter backdrop
            woodSr.sortingOrder = -2;

            var laneComponents = new ConveyorLane[3];
            float[] laneYs = { 1.15f, -0.20f, -1.55f };
            for (int i = 0; i < 3; i++)
            {
                var laneGo = (GameObject)PrefabUtility.InstantiatePrefab(lanePrefab);
                laneGo.name = $"ConveyorLane_{i}";
                laneGo.transform.SetParent(conveyorGo.transform, false);
                laneGo.transform.localPosition = new Vector3(0f, laneYs[i], 0f);
                laneComponents[i] = laneGo.GetComponent<ConveyorLane>();
            }

            var conveyorManager = conveyorGo.AddComponent<ConveyorManager>();
            var cmSo = new SerializedObject(conveyorManager);
            var lanesProp = cmSo.FindProperty("lanes");
            lanesProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                lanesProp.GetArrayElementAtIndex(i).objectReferenceValue = laneComponents[i];
            }
            cmSo.FindProperty("plateSpawner").objectReferenceValue = spawner;
            cmSo.ApplyModifiedPropertiesWithoutUndo();

            var orderBoardGo = new GameObject("OrderBoardController");
            orderBoardGo.transform.SetParent(gameplayRoot.transform, false);
            orderBoardGo.AddComponent<OrderBoardController>();

            var mergeGo = new GameObject("OrderTableMergeController");
            mergeGo.transform.SetParent(gameplayRoot.transform, false);
            var mergeController = mergeGo.AddComponent<OrderTableMergeController>();

            var inputGo = new GameObject("PlateInputHandler");
            inputGo.transform.SetParent(gameplayRoot.transform, false);
            var inputHandler = inputGo.AddComponent<PlateInputHandler>();

            // Canvas (1080x1920 ScaleWithScreenSize)
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildGameplayHudUi(canvasGo.transform, whiteSprite, woodUi, inputHandler, scoreTracker, mergeController, mainCam, conveyorManager, spawner);
            BuildLevelSelectUi(canvasGo.transform, whiteSprite, woodUi);
            BuildHomeScreenUi(canvasGo.transform, whiteSprite, woodUi);
            BuildIntroCutsceneUi(canvasGo.transform, whiteSprite, woodUi);
            BuildPausePopupUi(canvasGo.transform, whiteSprite, woodUi);
            BuildResultPopupUi(canvasGo.transform, whiteSprite, woodUi);

            // Always reload persistent catalog assets from AssetDatabase (never use ??= on UnityEngine.Object)
            sushiCatalog = AssetDatabase.LoadAssetAtPath<SushiCatalogSO>($"{DataRoot}/SushiCatalog.asset");
            defectCatalog = AssetDatabase.LoadAssetAtPath<DefectCatalogSO>($"{DataRoot}/DefectCatalog.asset");
            boosterConfig = AssetDatabase.LoadAssetAtPath<BoosterConfigSO>($"{DataRoot}/BoosterConfig.asset");
            skinConfig = AssetDatabase.LoadAssetAtPath<OttySkinConfigSO>($"{DataRoot}/OttySkinConfig.asset");
            levelDatabase = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>($"{DataRoot}/LevelDatabase.asset");

            var finalGmSo = new SerializedObject(gameManager);
            finalGmSo.FindProperty("levelDatabase").objectReferenceValue = levelDatabase;
            finalGmSo.FindProperty("sushiCatalog").objectReferenceValue = sushiCatalog;
            finalGmSo.FindProperty("defectCatalog").objectReferenceValue = defectCatalog;
            finalGmSo.FindProperty("boosterConfig").objectReferenceValue = boosterConfig;
            finalGmSo.FindProperty("ottySkinConfig").objectReferenceValue = skinConfig;
            finalGmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gameManager);
            EditorSceneManager.MarkSceneDirty(scene);

            VerifyZeroMissingScripts(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void BuildGameplayHudUi(
            Transform canvasTransform,
            Sprite whiteSprite,
            WoodUiSprites woodUi,
            PlateInputHandler inputHandler,
            ScoreHygieneTracker scoreTracker,
            OrderTableMergeController mergeController,
            Camera mainCam,
            ConveyorManager conveyorManager,
            PlateSpawner spawner)
        {
            Sprite heartSprite = LoadMockupSprite("heart.png");
            Sprite soundBtnSprite = LoadMockupSprite("button of sound 1.png");
            Sprite soundOnSprite = LoadMockupSprite("icons sound on 1.png");
            Sprite pauseSprite = LoadMockupSprite("Pause (1).png") ?? LoadMockupSprite("Pause.png");
            Sprite ottyNeutral = LoadMockupSprite("gif 1.png");
            Sprite ottyHappy = LoadMockupSprite("image 7.png");
            Sprite ottySweat = LoadMockupSprite("image 8.png");
            Sprite ottyDefault = ottyNeutral ?? ottyHappy;

            var controllerGo = CreateUiObject("GameplayHudView", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var hud = controllerGo.AddComponent<GameplayHudView>();

            var panelRoot = CreateUiObject("GameplayHudPanel", controllerGo.transform);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            panelRoot.AddComponent<SafeAreaFitter>();

            // =========================================================================
            // ZONE 1: TOP BAR (y: 0.895 .. 0.996) — Warm Wood Plank Bar, 1 tidy row
            // =========================================================================
            var header = CreateUiPanel("TopHeader", panelRoot.transform, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(header.GetComponent<Image>(), woodUi.WoodBoard, woodUi.WoodBoard != null ? Color.white : ColorSushiPalette.DarkTeal);
            SetAnchoredRect(header.GetComponent<RectTransform>(), new Vector2(0.01f, 0.895f), new Vector2(0.99f, 0.996f));
            header.GetComponent<Image>().raycastTarget = false;

            var levelPill = CreateUiPanel("LevelBadgePill", header.transform, Color.white, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite);
            ApplySlicedSprite(levelPill.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            levelPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(levelPill.GetComponent<RectTransform>(), new Vector2(0.014f, 0.12f), new Vector2(0.154f, 0.88f));
            var levelBadge = CreateText("LevelBadge", levelPill.transform, "MÀN 1", 32, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 22, singleLine: true);
            StretchWithPadding(levelBadge.rectTransform, 10f, 6f);

            var hygieneHeart = CreateUiPanel("HygieneHeart", header.transform, Color.white, heartSprite != null ? heartSprite : whiteSprite).GetComponent<Image>();
            hygieneHeart.preserveAspect = true;
            hygieneHeart.raycastTarget = false;
            SetAnchoredRect(hygieneHeart.rectTransform, new Vector2(0.158f, 0.18f), new Vector2(0.208f, 0.82f));

            var hygieneCard = CreateUiPanel("HygieneCard", header.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(hygieneCard.GetComponent<Image>(), woodUi.CardCream, Color.white);
            hygieneCard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(hygieneCard.GetComponent<RectTransform>(), new Vector2(0.212f, 0.12f), new Vector2(0.456f, 0.88f));

            var hygieneBg = CreateUiPanel("HygieneBg", hygieneCard.transform, new Color(0.28f, 0.36f, 0.38f, 0.90f), whiteSprite);
            hygieneBg.GetComponent<Image>().raycastTarget = false;
            StretchWithPadding(hygieneBg.GetComponent<RectTransform>(), 8f, 9f);
            var hygieneFill = CreateUiPanel("HygieneFill", hygieneBg.transform, ColorSushiPalette.BrightTurquoise, whiteSprite);
            StretchFull(hygieneFill.GetComponent<RectTransform>());
            var hygieneFillImg = hygieneFill.GetComponent<Image>();
            hygieneFillImg.type = Image.Type.Filled;
            hygieneFillImg.fillMethod = Image.FillMethod.Horizontal;
            hygieneFillImg.raycastTarget = false;

            var hygieneText = CreateText("HygieneText", hygieneCard.transform, "VỆ SINH 500/500", 30, Color.white, TextAnchor.MiddleCenter, minFontSize: 20, singleLine: true);
            StretchWithPadding(hygieneText.rectTransform, 12f, 6f);

            var statsCard = CreateUiPanel("ScoreAccuracyCard", header.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(statsCard.GetComponent<Image>(), woodUi.CardCream, Color.white);
            statsCard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(statsCard.GetComponent<RectTransform>(), new Vector2(0.464f, 0.10f), new Vector2(0.668f, 0.90f));

            var goldText = CreateText("GoldText", statsCard.transform, "ĐIỂM: 0", 30, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 20, singleLine: true);
            StretchWithPadding(goldText.rectTransform, 10f, 2f, new Vector2(0f, 0.50f), new Vector2(1f, 0.96f));

            var accText = CreateText("AccuracyText", statsCard.transform, "CHÍNH XÁC 100%", 26, ColorSushiPalette.DeepMaroon, TextAnchor.MiddleCenter, minFontSize: 18, singleLine: true);
            StretchWithPadding(accText.rectTransform, 10f, 2f, new Vector2(0f, 0.06f), new Vector2(1f, 0.50f));

            var crabBg = CreateUiPanel("CrabCoinsBg", header.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(crabBg.GetComponent<Image>(), woodUi.SubHeaderWood, Color.white);
            crabBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(crabBg.GetComponent<RectTransform>(), new Vector2(0.674f, 0.12f), new Vector2(0.818f, 0.88f));
            var crabText = CreateText("CrabCoinsText", crabBg.transform, "CUA: 0", 30, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 20, singleLine: true);
            StretchWithPadding(crabText.rectTransform, 12f, 6f);

            var soundBtn = CreateButton("SoundToggleButton", header.transform, "", Color.white, EspressoBrown, soundBtnSprite != null ? soundBtnSprite : woodUi.ButtonPeach, out _);
            var soundBtnImg = soundBtn.GetComponent<Image>();
            soundBtnImg.preserveAspect = true;
            SetAnchoredRect(soundBtn.GetComponent<RectTransform>(), new Vector2(0.826f, 0.13f), new Vector2(0.902f, 0.87f));
            var soundIconImg = CreateUiPanel("SoundIcon", soundBtn.transform, Color.white, soundOnSprite != null ? soundOnSprite : whiteSprite).GetComponent<Image>();
            soundIconImg.preserveAspect = true;
            soundIconImg.raycastTarget = false;
            SetAnchoredRect(soundIconImg.rectTransform, new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f));

            var pauseBtn = CreateButton("PauseButton", header.transform, pauseSprite != null ? "" : "||", Color.white, EspressoBrown, pauseSprite != null ? pauseSprite : woodUi.ButtonGold, out _);
            pauseBtn.GetComponent<Image>().preserveAspect = true;
            SetAnchoredRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(0.910f, 0.13f), new Vector2(0.986f, 0.87f));

            // =========================================================================
            // ZONE 2: PLAY AREA — Otty + Order Board + Guest ABOVE belt (y: 0.732..0.894),
            // leaving y: 0.252..0.725 completely unobstructed for spotting C1..C3 defects!
            // =========================================================================
            var ottyGo = CreateUiPanel("OttyCharacterView", panelRoot.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(ottyGo.GetComponent<Image>(), woodUi.CardCream, Color.white);
            ottyGo.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(ottyGo.GetComponent<RectTransform>(), new Vector2(0.015f, 0.732f), new Vector2(0.195f, 0.894f));
            var ottyView = ottyGo.AddComponent<OttyCharacterView>();
            var ottyPortrait = CreateUiPanel("Portrait", ottyGo.transform, Color.white, ottyDefault != null ? ottyDefault : whiteSprite).GetComponent<Image>();
            ottyPortrait.preserveAspect = true;
            ottyPortrait.raycastTarget = false;
            SetAnchoredRect(ottyPortrait.rectTransform, new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.78f));

            var ottyRing = CreateUiPanel("ExprRing", ottyGo.transform, ColorSushiPalette.BrightTurquoise, whiteSprite).GetComponent<Image>();
            ottyRing.raycastTarget = false;
            SetAnchoredRect(ottyRing.rectTransform, new Vector2(0.07f, 0.05f), new Vector2(0.93f, 0.23f));
            var ottyExprTxt = CreateText("ExprText", ottyRing.transform, "BÌNH TĨNH", 24, Color.white, TextAnchor.MiddleCenter, minFontSize: 16, singleLine: true);
            StretchWithPadding(ottyExprTxt.rectTransform, 8f, 2f);

            var ottyBadge = CreateUiPanel("SkinBadge", ottyGo.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite).GetComponent<Image>();
            ApplySlicedSprite(ottyBadge, woodUi.SubHeaderWood, Color.white);
            ottyBadge.raycastTarget = false;
            SetAnchoredRect(ottyBadge.rectTransform, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.96f));
            var ottyBadgeTxt = CreateText("SkinText", ottyBadge.transform, "BẾP TRƯỞNG", 24, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 16, singleLine: true);
            StretchWithPadding(ottyBadgeTxt.rectTransform, 8f, 2f);

            var ottySo = new SerializedObject(ottyView);
            ottySo.FindProperty("ottyPortraitImage").objectReferenceValue = ottyPortrait;
            ottySo.FindProperty("skinBadgeImage").objectReferenceValue = ottyBadge;
            ottySo.FindProperty("expressionRingImage").objectReferenceValue = ottyRing;
            ottySo.FindProperty("skinBadgeText").objectReferenceValue = ottyBadgeTxt;
            ottySo.FindProperty("expressionText").objectReferenceValue = ottyExprTxt;
            var skinSlotsProp = ottySo.FindProperty("skinSlots");
            skinSlotsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                SerializedProperty slot = skinSlotsProp.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("skinId").enumValueIndex = i;
                if (i == 0 && ottyDefault != null)
                {
                    slot.FindPropertyRelative("fallbackSprite").objectReferenceValue = ottyDefault;
                    SerializedProperty exprs = slot.FindPropertyRelative("expressions");
                    exprs.arraySize = 6;
                    exprs.GetArrayElementAtIndex(0).objectReferenceValue = ottyDefault;
                    exprs.GetArrayElementAtIndex(1).objectReferenceValue = ottyHappy ?? ottyDefault;
                    exprs.GetArrayElementAtIndex(2).objectReferenceValue = ottyHappy ?? ottyDefault;
                    exprs.GetArrayElementAtIndex(3).objectReferenceValue = ottySweat ?? ottyDefault;
                    exprs.GetArrayElementAtIndex(4).objectReferenceValue = ottySweat ?? ottyDefault;
                    exprs.GetArrayElementAtIndex(5).objectReferenceValue = ottySweat ?? ottyDefault;
                }
            }
            ottySo.ApplyModifiedPropertiesWithoutUndo();

            var orderBoard = CreateUiPanel("OrderBoardTablet", panelRoot.transform, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(orderBoard.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            orderBoard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(orderBoard.GetComponent<RectTransform>(), new Vector2(0.205f, 0.732f), new Vector2(0.795f, 0.894f));
            var orderBoardLayout = orderBoard.AddComponent<HorizontalLayoutGroup>();
            orderBoardLayout.padding = new RectOffset(14, 14, 12, 12);
            orderBoardLayout.spacing = 10f;
            orderBoardLayout.childAlignment = TextAnchor.MiddleCenter;
            orderBoardLayout.childControlWidth = true;
            orderBoardLayout.childControlHeight = true;
            orderBoardLayout.childForceExpandWidth = true;
            orderBoardLayout.childForceExpandHeight = true;

            var orderSlotsPropList = new (GameObject root, Image icon, Text name, Text star, Image badge)[3];
            for (int i = 0; i < 3; i++)
            {
                var slotRoot = CreateUiPanel($"OrderSlot_{i}", orderBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
                ApplySlicedSprite(slotRoot.GetComponent<Image>(), woodUi.CardCream, Color.white);
                slotRoot.GetComponent<Image>().raycastTarget = false;
                var slotLe = slotRoot.AddComponent<LayoutElement>();
                slotLe.flexibleWidth = 1f;
                slotLe.flexibleHeight = 1f;

                var icon = CreateUiPanel("Icon", slotRoot.transform, Color.white, whiteSprite).GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                SetAnchoredRect(icon.rectTransform, new Vector2(0.08f, 0.22f), new Vector2(0.45f, 0.86f));

                var nameTxt = CreateText("DishName", slotRoot.transform, "Cá Hồi", 28, EspressoBrown, TextAnchor.MiddleLeft, minFontSize: 18, singleLine: false);
                StretchWithPadding(nameTxt.rectTransform, 6f, 4f, new Vector2(0.45f, 0.44f), new Vector2(0.94f, 0.92f));

                var starTxt = CreateText("StarText", slotRoot.transform, "★", 30, StarAmber, TextAnchor.MiddleLeft, minFontSize: 20, singleLine: true);
                StretchWithPadding(starTxt.rectTransform, 6f, 2f, new Vector2(0.45f, 0.10f), new Vector2(0.94f, 0.46f));

                var badge = CreateUiPanel("DoneBadge", slotRoot.transform, ColorSushiPalette.BrightTurquoise, whiteSprite).GetComponent<Image>();
                badge.raycastTarget = false;
                SetAnchoredRect(badge.rectTransform, new Vector2(0.76f, 0.68f), new Vector2(0.93f, 0.90f));
                badge.gameObject.SetActive(false);
                orderSlotsPropList[i] = (slotRoot, icon, nameTxt, starTxt, badge);
            }

            List<Sprite> guestSprites = LoadAllSpritesInFolder(GuestSpritesDir);
            var guestFrame = CreateUiPanel("GuestPortraitFrame", panelRoot.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(guestFrame.GetComponent<Image>(), woodUi.CardCream, Color.white);
            guestFrame.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(guestFrame.GetComponent<RectTransform>(), new Vector2(0.805f, 0.732f), new Vector2(0.985f, 0.894f));
            var guestImg = CreateUiPanel("GuestPortrait", guestFrame.transform, Color.white, guestSprites.Count > 0 ? guestSprites[0] : whiteSprite).GetComponent<Image>();
            guestImg.preserveAspect = true;
            guestImg.raycastTarget = false;
            SetAnchoredRect(guestImg.rectTransform, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.93f));
            var ordersBand = CreateUiPanel("OrdersBadge", guestFrame.transform, Color.white, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite);
            ApplySlicedSprite(ordersBand.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ordersBand.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(ordersBand.GetComponent<RectTransform>(), new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.28f));
            var ordersText = CreateText("OrdersProgressText", ordersBand.transform, "ĐƠN HÀNG 0", 24, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 16, singleLine: true);
            StretchWithPadding(ordersText.rectTransform, 8f, 2f);

            // Slim transient banners at top/bottom edge of conveyor (never blocking raycasts)
            var comboBanner = CreateUiPanel("ComboBanner", panelRoot.transform, Color.white, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite);
            ApplySlicedSprite(comboBanner.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            comboBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(comboBanner.GetComponent<RectTransform>(), new Vector2(0.22f, 0.674f), new Vector2(0.78f, 0.724f));
            var comboText = CreateText("ComboText", comboBanner.transform, "COMBO x2", 34, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 24, singleLine: true);
            StretchWithPadding(comboText.rectTransform, 20f, 6f);
            var frenzyTag = CreateText("FrenzyTag", comboBanner.transform, "FRENZY!", 28, ColorSushiPalette.DeepMaroon, TextAnchor.MiddleRight, minFontSize: 20, singleLine: true);
            StretchWithPadding(frenzyTag.rectTransform, 14f, 6f, new Vector2(0.68f, 0f), new Vector2(0.98f, 1f));
            frenzyTag.gameObject.SetActive(false);
            comboBanner.SetActive(false);

            var bossBanner = CreateUiPanel("BossWarningBanner", panelRoot.transform, ColorSushiPalette.DeepMaroon, whiteSprite);
            bossBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(bossBanner.GetComponent<RectTransform>(), new Vector2(0.08f, 0.626f), new Vector2(0.92f, 0.674f));
            var bossText = CreateText("BossBannerText", bossBanner.transform, "CẢNH BÁO BOSS!", 32, Color.white, TextAnchor.MiddleCenter, minFontSize: 22, singleLine: true);
            StretchWithPadding(bossText.rectTransform, 20f, 6f);
            bossBanner.SetActive(false);

            var tutBanner = CreateUiPanel("TutorialHintBanner", panelRoot.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(tutBanner.GetComponent<Image>(), woodUi.CardCream, Color.white);
            tutBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(tutBanner.GetComponent<RectTransform>(), new Vector2(0.04f, 0.256f), new Vector2(0.96f, 0.324f));
            var tutText = CreateText("TutorialHintText", tutBanner.transform, "", 30, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 22, singleLine: false);
            StretchWithPadding(tutText.rectTransform, 22f, 8f);
            tutBanner.SetActive(false);

            // =========================================================================
            // ZONE 3: THUMB ZONE (y: 0.004 .. 0.252) — Wood Counter + Merge Table + Trash Bin + 4 Boosters
            // =========================================================================
            var counter = CreateUiPanel("BottomCounter", panelRoot.transform, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(counter.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            counter.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(counter.GetComponent<RectTransform>(), new Vector2(0.01f, 0.004f), new Vector2(0.99f, 0.252f));

            var orderTable = CreateUiPanel("OrderTableDropArea", counter.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(orderTable.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            orderTable.GetComponent<Image>().raycastTarget = false;
            var orderTableRt = orderTable.GetComponent<RectTransform>();
            SetAnchoredRect(orderTableRt, new Vector2(0.02f, 0.37f), new Vector2(0.715f, 0.955f));

            var mergeHeader = CreateText("OrderTableTitle", orderTable.transform, "BÀN ORDER  •  GHÉP 1★ → 3★", 28, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 20, singleLine: true);
            StretchWithPadding(mergeHeader.rectTransform, 16f, 2f, new Vector2(0.03f, 0.77f), new Vector2(0.97f, 0.97f));

            var mergeRow = CreateUiObject("MergeSlotsRow", orderTable.transform);
            SetAnchoredRect(mergeRow.GetComponent<RectTransform>(), new Vector2(0.03f, 0.07f), new Vector2(0.97f, 0.78f));
            var mergeRowLayout = mergeRow.AddComponent<HorizontalLayoutGroup>();
            mergeRowLayout.padding = new RectOffset(8, 8, 4, 4);
            mergeRowLayout.spacing = 12f;
            mergeRowLayout.childAlignment = TextAnchor.MiddleCenter;
            mergeRowLayout.childControlWidth = true;
            mergeRowLayout.childControlHeight = true;
            mergeRowLayout.childForceExpandWidth = true;
            mergeRowLayout.childForceExpandHeight = true;

            var mergeWidgets = new (GameObject root, Image bg, Image icon, Text star, Button btn)[3];
            for (int i = 0; i < 3; i++)
            {
                var mSlot = CreateUiPanel($"MergeSlot_{i}", mergeRow.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
                ApplySlicedSprite(mSlot.GetComponent<Image>(), woodUi.CardCream, Color.white);
                var mLe = mSlot.AddComponent<LayoutElement>();
                mLe.flexibleWidth = 1f;
                mLe.flexibleHeight = 1f;
                var mBg = mSlot.GetComponent<Image>();
                var mBtn = mSlot.AddComponent<Button>();

                var mIcon = CreateUiPanel("DishIcon", mSlot.transform, Color.white, whiteSprite).GetComponent<Image>();
                mIcon.preserveAspect = true;
                mIcon.raycastTarget = false;
                SetAnchoredRect(mIcon.rectTransform, new Vector2(0.14f, 0.28f), new Vector2(0.86f, 0.90f));
                mIcon.enabled = false;

                var mStar = CreateText("Star", mSlot.transform, "", 30, StarAmber, TextAnchor.MiddleCenter, minFontSize: 22, singleLine: true);
                StretchWithPadding(mStar.rectTransform, 8f, 2f, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.32f));
                mergeWidgets[i] = (mSlot, mBg, mIcon, mStar, mBtn);
            }

            Dictionary<string, Sprite> trashSprites = LoadSpriteMap(TrashSpritesDir);
            Sprite binClose = ResolveSpriteByName(trashSprites, "bin_close.png");
            Sprite binOpen = ResolveSpriteByName(trashSprites, "bin_open.png");
            Sprite binOpen2 = ResolveSpriteByName(trashSprites, "bin_open_2.png");
            Sprite binFull = ResolveSpriteByName(trashSprites, "bin_full.png");

            var trashFrame = CreateUiPanel("TrashSlotTray", counter.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(trashFrame.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            trashFrame.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(trashFrame.GetComponent<RectTransform>(), new Vector2(0.732f, 0.37f), new Vector2(0.980f, 0.955f));

            var trashBin = CreateUiPanel("TrashBinDropArea", counter.transform, Color.white, binClose != null ? binClose : whiteSprite);
            var trashBinRt = trashBin.GetComponent<RectTransform>();
            SetAnchoredRect(trashBinRt, new Vector2(0.732f, 0.37f), new Vector2(0.980f, 0.955f));
            var trashImg = trashBin.GetComponent<Image>();
            trashImg.preserveAspect = true;
            trashImg.raycastTarget = false;
            var trashTag = CreateUiPanel("TrashLabelBg", trashBin.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(trashTag.GetComponent<Image>(), woodUi.CardCream, Color.white);
            trashTag.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(trashTag.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.27f));
            var trashLbl = CreateText("TrashLabel", trashTag.transform, "THÙNG RÁC", 24, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 16, singleLine: true);
            StretchWithPadding(trashLbl.rectTransform, 10f, 2f);

            // 4 Booster Buttons (even HorizontalLayoutGroup row along bottom thumb zone)
            var boosterBar = CreateUiObject("BoosterBar", counter.transform);
            SetAnchoredRect(boosterBar.GetComponent<RectTransform>(), new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.335f));
            var boosterLayout = boosterBar.AddComponent<HorizontalLayoutGroup>();
            boosterLayout.padding = new RectOffset(4, 4, 2, 2);
            boosterLayout.spacing = 12f;
            boosterLayout.childAlignment = TextAnchor.MiddleCenter;
            boosterLayout.childControlWidth = true;
            boosterLayout.childControlHeight = true;
            boosterLayout.childForceExpandWidth = true;
            boosterLayout.childForceExpandHeight = true;

            var boosterData = new (Button btn, Image fill, Text txt, BoosterType type)[4];
            Sprite[] boosterIcons =
            {
                LoadMockupSprite("Hint 1.png"),
                LoadMockupSprite("Hint 3.png"),
                LoadMockupSprite("Hint 2.png"),
                ottyDefault
            };
            string[] boosterNames = { "LÚP", "ĐẢO", "BĂNG", "OTTY" };
            for (int i = 0; i < 4; i++)
            {
                Sprite btnSprite = i == 3 ? woodUi.ButtonGold : woodUi.ButtonPeach;
                var bBtn = CreateButton(
                    $"Booster_{i}",
                    boosterBar.transform,
                    $"{boosterNames[i]} x0",
                    Color.white,
                    EspressoBrown,
                    btnSprite != null ? btnSprite : whiteSprite,
                    out Text bTxt);
                ApplySlicedSprite(bBtn.GetComponent<Image>(), btnSprite, Color.white);
                var bLe = bBtn.gameObject.AddComponent<LayoutElement>();
                bLe.flexibleWidth = 1f;
                bLe.flexibleHeight = 1f;

                if (boosterIcons[i] != null)
                {
                    var bIcon = CreateUiPanel("BoosterIcon", bBtn.transform, Color.white, boosterIcons[i]).GetComponent<Image>();
                    bIcon.preserveAspect = true;
                    bIcon.raycastTarget = false;
                    SetAnchoredRect(bIcon.rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.35f, 0.84f));
                    bTxt.alignment = TextAnchor.MiddleCenter;
                    bTxt.fontSize = 28;
                    bTxt.resizeTextMaxSize = 28;
                    bTxt.resizeTextMinSize = 20;
                    StretchWithPadding(bTxt.rectTransform, 8f, 6f, new Vector2(0.35f, 0.10f), new Vector2(0.95f, 0.90f));
                }

                var cdFill = CreateUiPanel("CooldownFill", bBtn.transform, new Color(0.18f, 0.09f, 0.04f, 0.58f), whiteSprite).GetComponent<Image>();
                StretchWithPadding(cdFill.rectTransform, 8f, 8f);
                cdFill.type = Image.Type.Filled;
                cdFill.fillMethod = Image.FillMethod.Radial360;
                cdFill.fillOrigin = (int)Image.Origin360.Top;
                cdFill.fillClockwise = true;
                cdFill.fillAmount = 0f;
                cdFill.raycastTarget = false;
                boosterData[i] = (bBtn, cdFill, bTxt, (BoosterType)i);
            }

            // Wire GameplayHudView serialized fields
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            hudSo.FindProperty("headerBackground").objectReferenceValue = header.GetComponent<Image>();
            hudSo.FindProperty("counterSurface").objectReferenceValue = counter.GetComponent<Image>();
            hudSo.FindProperty("hygieneFillBar").objectReferenceValue = hygieneFillImg;
            hudSo.FindProperty("hygieneHeartIcon").objectReferenceValue = hygieneHeart;
            hudSo.FindProperty("hygieneText").objectReferenceValue = hygieneText;
            hudSo.FindProperty("accuracyText").objectReferenceValue = accText;
            hudSo.FindProperty("goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("crabCoinsText").objectReferenceValue = crabText;
            hudSo.FindProperty("ordersProgressText").objectReferenceValue = ordersText;
            hudSo.FindProperty("levelBadgeText").objectReferenceValue = levelBadge;
            hudSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            hudSo.FindProperty("soundToggleButton").objectReferenceValue = soundBtn;
            hudSo.FindProperty("soundIconImage").objectReferenceValue = soundIconImg;
            hudSo.FindProperty("comboBannerRoot").objectReferenceValue = comboBanner;
            hudSo.FindProperty("comboBannerBackground").objectReferenceValue = comboBanner.GetComponent<Image>();
            hudSo.FindProperty("comboText").objectReferenceValue = comboText;
            hudSo.FindProperty("frenzyTag").objectReferenceValue = frenzyTag.gameObject;
            hudSo.FindProperty("orderBoardTabletImage").objectReferenceValue = orderBoard.GetComponent<Image>();
            hudSo.FindProperty("guestPortraitImage").objectReferenceValue = guestImg;

            var guestArr = hudSo.FindProperty("guestPortraits");
            guestArr.arraySize = guestSprites.Count;
            for (int i = 0; i < guestSprites.Count; i++)
            {
                guestArr.GetArrayElementAtIndex(i).objectReferenceValue = guestSprites[i];
            }

            var orderArr = hudSo.FindProperty("orderSlots");
            orderArr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty el = orderArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("root").objectReferenceValue = orderSlotsPropList[i].root;
                el.FindPropertyRelative("dishIcon").objectReferenceValue = orderSlotsPropList[i].icon;
                el.FindPropertyRelative("dishNameText").objectReferenceValue = orderSlotsPropList[i].name;
                el.FindPropertyRelative("starText").objectReferenceValue = orderSlotsPropList[i].star;
                el.FindPropertyRelative("fulfilledBadge").objectReferenceValue = orderSlotsPropList[i].badge;
            }

            var mergeArr = hudSo.FindProperty("mergeSlots");
            mergeArr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty el = mergeArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("root").objectReferenceValue = mergeWidgets[i].root;
                el.FindPropertyRelative("background").objectReferenceValue = mergeWidgets[i].bg;
                el.FindPropertyRelative("dishIcon").objectReferenceValue = mergeWidgets[i].icon;
                el.FindPropertyRelative("starText").objectReferenceValue = mergeWidgets[i].star;
                el.FindPropertyRelative("discardButton").objectReferenceValue = mergeWidgets[i].btn;
            }

            hudSo.FindProperty("trashBinImage").objectReferenceValue = trashImg;
            hudSo.FindProperty("binCloseSprite").objectReferenceValue = binClose;
            hudSo.FindProperty("binOpenSprite").objectReferenceValue = binOpen;
            hudSo.FindProperty("binOpenHoverSprite").objectReferenceValue = binOpen2;
            hudSo.FindProperty("binFullSprite").objectReferenceValue = binFull;

            var boosterArr = hudSo.FindProperty("boosterButtons");
            boosterArr.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                SerializedProperty el = boosterArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("boosterType").enumValueIndex = (int)boosterData[i].type;
                el.FindPropertyRelative("button").objectReferenceValue = boosterData[i].btn;
                el.FindPropertyRelative("cooldownFill").objectReferenceValue = boosterData[i].fill;
                el.FindPropertyRelative("stockText").objectReferenceValue = boosterData[i].txt;
            }

            hudSo.FindProperty("bossBannerRoot").objectReferenceValue = bossBanner;
            hudSo.FindProperty("bossBannerBackground").objectReferenceValue = bossBanner.GetComponent<Image>();
            hudSo.FindProperty("bossBannerText").objectReferenceValue = bossText;
            hudSo.FindProperty("tutorialBannerRoot").objectReferenceValue = tutBanner;
            hudSo.FindProperty("tutorialBannerText").objectReferenceValue = tutText;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire PlateInputHandler to scene targets
            var inputSo = new SerializedObject(inputHandler);
            inputSo.FindProperty("worldCamera").objectReferenceValue = mainCam;
            inputSo.FindProperty("conveyorManager").objectReferenceValue = conveyorManager;
            inputSo.FindProperty("plateSpawner").objectReferenceValue = spawner;
            inputSo.FindProperty("trashBinTargetComponent").objectReferenceValue = scoreTracker;
            inputSo.FindProperty("trashBinRect").objectReferenceValue = trashBinRt;
            inputSo.FindProperty("orderDropTargetComponent").objectReferenceValue = mergeController;
            inputSo.FindProperty("orderTableRect").objectReferenceValue = orderTableRt;
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static void BuildLevelSelectUi(Transform canvasTransform, Sprite whiteSprite, WoodUiSprites woodUi)
        {
            Sprite[] boosterIcons =
            {
                LoadMockupSprite("Hint 1.png"),
                LoadMockupSprite("Hint 3.png"),
                LoadMockupSprite("Hint 2.png"),
                LoadMockupSprite("gif 1.png")
            };

            var controllerGo = CreateUiObject("LevelSelectView", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var view = controllerGo.AddComponent<LevelSelectView>();

            // Outer deep ocean-teal border (#006B7B) framing the Japanese Wooden Menu Board
            var panelRoot = CreateUiPanel("LevelSelectPanel", controllerGo.transform, ColorSushiPalette.DarkTeal, whiteSprite);
            StretchFull(panelRoot.GetComponent<RectTransform>());

            var safeRoot = CreateSafeAreaContainer(panelRoot.transform);

            var woodBoard = CreateUiPanel("WoodBoard", safeRoot, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(woodBoard.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            SetAnchoredRect(woodBoard.GetComponent<RectTransform>(), new Vector2(0.022f, 0.014f), new Vector2(0.978f, 0.986f));

            AddBoardHangingHole(woodBoard.transform, woodUi.HangingHole ?? whiteSprite);

            // 1. Top Ornate Cream Title Banner (matching ui_reference_wood_menu.jpg, exact game title!)
            var titleBanner = CreateUiPanel("TitleBanner", woodBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(titleBanner.GetComponent<Image>(), woodUi.CardCream, Color.white);
            titleBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(titleBanner.GetComponent<RectTransform>(), new Vector2(0.038f, 0.880f), new Vector2(0.962f, 0.954f));
            var title = CreateText("Title", titleBanner.transform, "◆  OTTERSHI: SUSHI EMERGENCY  ◆", 48, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 30, singleLine: true);
            StretchWithPadding(title.rectTransform, 24f, 10f);

            // 2. Sub-Header Warm Wood Pill ("CHỌN MÀN • 0 ĐỒNG CUA")
            var crabHeaderBg = CreateUiPanel("CrabCoinsHeaderBg", woodBoard.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(crabHeaderBg.GetComponent<Image>(), woodUi.SubHeaderWood, Color.white);
            crabHeaderBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(crabHeaderBg.GetComponent<RectTransform>(), new Vector2(0.08f, 0.818f), new Vector2(0.92f, 0.872f));
            var crabHeader = CreateText("CrabCoinsHeader", crabHeaderBg.transform, "CHỌN MÀN  •  0 ĐỒNG CUA", 38, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            StretchWithPadding(crabHeader.rectTransform, 22f, 8f);

            // 3. 3 Rounded Pill Tabs ("30 Màn" | "Booster" | "Skin Otty")
            var tabRow = CreateUiObject("TabRow", woodBoard.transform);
            SetAnchoredRect(tabRow.GetComponent<RectTransform>(), new Vector2(0.038f, 0.742f), new Vector2(0.962f, 0.808f));
            var tabLayout = tabRow.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 14f;
            tabLayout.childAlignment = TextAnchor.MiddleCenter;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            var levelsTabBtn = CreateButton("LevelsTabBtn", tabRow.transform, "30 Màn", Color.white, EspressoBrown, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite, out Text t0);
            ApplySlicedSprite(levelsTabBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(t0, 40, 28, singleLine: true);

            var shopTabBtn = CreateButton("ShopTabBtn", tabRow.transform, "Booster", Color.white, EspressoBrown, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite, out Text t1);
            ApplySlicedSprite(shopTabBtn.GetComponent<Image>(), woodUi.CardCream, Color.white);
            ConfigureTextScale(t1, 40, 28, singleLine: true);

            var skinsTabBtn = CreateButton("SkinsTabBtn", tabRow.transform, "Skin Otty", Color.white, EspressoBrown, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite, out Text t2);
            ApplySlicedSprite(skinsTabBtn.GetComponent<Image>(), woodUi.CardCream, Color.white);
            ConfigureTextScale(t2, 40, 28, singleLine: true);

            // 4. Inner Warm Cream List Tray (#FCEAC8, #5A2D16 border) holding ScrollRect list + 2 Bottom CTAs
            var innerTray = CreateUiPanel("InnerTray", woodBoard.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(innerTray.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            innerTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(innerTray.GetComponent<RectTransform>(), new Vector2(0.038f, 0.022f), new Vector2(0.962f, 0.730f));

            // Tab 0: 30 Levels vertical scrollable card list
            var levelsPanel = CreateVerticalScrollList("LevelsTabPanel", innerTray.transform, whiteSprite, out RectTransform levelsContent);
            SetAnchoredRect(levelsPanel.GetComponent<RectTransform>(), new Vector2(0.022f, 0.242f), new Vector2(0.978f, 0.976f));

            var levelBtns = new Button[30];
            var levelLbls = new Text[30];
            var starLbls = new Text[30];
            for (int i = 0; i < 30; i++)
            {
                var btn = CreateButton(
                    $"LevelBtn_{i + 1}",
                    levelsContent,
                    $"Màn {i + 1} – Tập Sự Giữ Đĩa",
                    Color.white,
                    EspressoBrown,
                    woodUi.CardCream != null ? woodUi.CardCream : whiteSprite,
                    out Text lbl);
                ApplySlicedSprite(btn.GetComponent<Image>(), woodUi.CardCream, Color.white);
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 126f;
                le.minHeight = 126f;

                lbl.alignment = TextAnchor.MiddleLeft;
                ConfigureTextScale(lbl, 36, 26, singleLine: false);
                StretchWithPadding(lbl.rectTransform, 24f, 10f, new Vector2(0f, 0f), new Vector2(0.65f, 1f));

                var starsTxt = CreateText("Stars", btn.transform, "☆☆☆", 34, StarAmber, TextAnchor.MiddleRight, minFontSize: 28, singleLine: true);
                StretchWithPadding(starsTxt.rectTransform, 6f, 10f, new Vector2(0.63f, 0f), new Vector2(0.855f, 1f));

                AddRightPlayTriangle(btn.transform, woodUi.PlayTriangle ?? whiteSprite);

                levelBtns[i] = btn;
                levelLbls[i] = lbl;
                starLbls[i] = starsTxt;
            }

            // Tab 1: Booster Shop vertical scrollable card list
            var shopPanel = CreateVerticalScrollList("ShopTabPanel", innerTray.transform, whiteSprite, out RectTransform shopContent);
            SetAnchoredRect(shopPanel.GetComponent<RectTransform>(), new Vector2(0.022f, 0.242f), new Vector2(0.978f, 0.976f));

            var dynTag = CreateUiPanel("DynamicPricingTag", shopContent, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(dynTag.GetComponent<Image>(), woodUi.SubHeaderWood, new Color(1f, 0.88f, 0.82f, 1f));
            var dynLe = dynTag.AddComponent<LayoutElement>();
            dynLe.preferredHeight = 96f;
            dynLe.minHeight = 96f;
            var dynTxt = CreateText("DynamicPricingText", dynTag.transform, "+10% Giá Từ Lượt 4/Ngày", 36, ColorSushiPalette.DeepMaroon, TextAnchor.MiddleCenter, minFontSize: 26, singleLine: false);
            StretchWithPadding(dynTxt.rectTransform, 22f, 10f);
            dynTag.SetActive(false);

            var buyBtns = new Button[4];
            var priceTxts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var b = CreateButton(
                    $"BuyBooster_{i}",
                    shopContent,
                    $"Booster {i}",
                    Color.white,
                    EspressoBrown,
                    woodUi.CardCream != null ? woodUi.CardCream : whiteSprite,
                    out Text t);
                ApplySlicedSprite(b.GetComponent<Image>(), woodUi.CardCream, Color.white);
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 132f;
                le.minHeight = 132f;

                if (boosterIcons[i] != null)
                {
                    var bIcon = CreateUiPanel("BoosterIcon", b.transform, Color.white, boosterIcons[i]).GetComponent<Image>();
                    bIcon.preserveAspect = true;
                    bIcon.raycastTarget = false;
                    SetAnchoredRect(bIcon.rectTransform, new Vector2(0.03f, 0.16f), new Vector2(0.145f, 0.84f));
                    t.alignment = TextAnchor.MiddleLeft;
                    ConfigureTextScale(t, 36, 26, singleLine: false);
                    StretchWithPadding(t.rectTransform, 14f, 10f, new Vector2(0.145f, 0f), new Vector2(0.855f, 1f));
                }
                else
                {
                    t.alignment = TextAnchor.MiddleLeft;
                    ConfigureTextScale(t, 36, 26, singleLine: false);
                    StretchWithPadding(t.rectTransform, 24f, 10f, new Vector2(0f, 0f), new Vector2(0.855f, 1f));
                }

                AddRightPlayTriangle(b.transform, woodUi.PlayTriangle ?? whiteSprite);
                buyBtns[i] = b;
                priceTxts[i] = t;
            }

            var starterBtn = CreateButton(
                "StarterPackBtn",
                shopContent,
                "Gói Khởi Đầu",
                Color.white,
                EspressoBrown,
                woodUi.CardCream != null ? woodUi.CardCream : whiteSprite,
                out Text starterTxt);
            ApplySlicedSprite(starterBtn.GetComponent<Image>(), woodUi.CardCream, new Color(1f, 0.96f, 0.85f, 1f));
            var starterLe = starterBtn.gameObject.AddComponent<LayoutElement>();
            starterLe.preferredHeight = 136f;
            starterLe.minHeight = 136f;
            starterTxt.alignment = TextAnchor.MiddleLeft;
            ConfigureTextScale(starterTxt, 36, 26, singleLine: false);
            StretchWithPadding(starterTxt.rectTransform, 24f, 10f, new Vector2(0f, 0f), new Vector2(0.855f, 1f));
            AddRightPlayTriangle(starterBtn.transform, woodUi.PlayTriangle ?? whiteSprite);

            var survivalBtn = CreateButton(
                "SurvivalBundleBtn",
                shopContent,
                "Gói Sinh Tồn",
                Color.white,
                EspressoBrown,
                woodUi.CardCream != null ? woodUi.CardCream : whiteSprite,
                out Text survivalTxt);
            ApplySlicedSprite(survivalBtn.GetComponent<Image>(), woodUi.CardCream, new Color(1f, 0.94f, 0.84f, 1f));
            var survivalLe = survivalBtn.gameObject.AddComponent<LayoutElement>();
            survivalLe.preferredHeight = 136f;
            survivalLe.minHeight = 136f;
            survivalTxt.alignment = TextAnchor.MiddleLeft;
            ConfigureTextScale(survivalTxt, 36, 26, singleLine: false);
            StretchWithPadding(survivalTxt.rectTransform, 24f, 10f, new Vector2(0f, 0f), new Vector2(0.855f, 1f));
            AddRightPlayTriangle(survivalBtn.transform, woodUi.PlayTriangle ?? whiteSprite);
            shopPanel.SetActive(false);

            // Tab 2: Otty Skins vertical scrollable card list
            var skinsPanel = CreateVerticalScrollList("SkinsTabPanel", innerTray.transform, whiteSprite, out RectTransform skinsContent);
            SetAnchoredRect(skinsPanel.GetComponent<RectTransform>(), new Vector2(0.022f, 0.242f), new Vector2(0.978f, 0.976f));

            var skinBtns = new Button[5];
            var skinTxts = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                Sprite sCard = i == 0 ? woodUi.ButtonGold : woodUi.CardCream;
                var b = CreateButton(
                    $"SkinBtn_{i}",
                    skinsContent,
                    $"Skin {i}",
                    Color.white,
                    EspressoBrown,
                    sCard != null ? sCard : whiteSprite,
                    out Text t);
                ApplySlicedSprite(b.GetComponent<Image>(), sCard, Color.white);
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 132f;
                le.minHeight = 132f;
                t.alignment = TextAnchor.MiddleLeft;
                ConfigureTextScale(t, 36, 26, singleLine: false);
                StretchWithPadding(t.rectTransform, 24f, 10f, new Vector2(0f, 0f), new Vector2(0.855f, 1f));
                AddRightPlayTriangle(b.transform, woodUi.PlayTriangle ?? whiteSprite);
                skinBtns[i] = b;
                skinTxts[i] = t;
            }
            skinsPanel.SetActive(false);

            // 5. Bottom 2 Full-Width Action Buttons inside InnerTray (Honey-Gold CTA + Warm-Peach Back)
            var bottomCtas = CreateUiObject("BottomCtaStack", innerTray.transform);
            SetAnchoredRect(bottomCtas.GetComponent<RectTransform>(), new Vector2(0.032f, 0.020f), new Vector2(0.968f, 0.228f));
            var ctaLayout = bottomCtas.AddComponent<VerticalLayoutGroup>();
            ctaLayout.spacing = 12f;
            ctaLayout.childAlignment = TextAnchor.MiddleCenter;
            ctaLayout.childControlWidth = true;
            ctaLayout.childControlHeight = true;
            ctaLayout.childForceExpandWidth = true;
            ctaLayout.childForceExpandHeight = true;

            var startChallengeBtn = CreateButton(
                "StartChallengeBtn",
                bottomCtas.transform,
                "◆  Bắt Đầu Chơi  ◆",
                Color.white,
                EspressoBrown,
                woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite,
                out Text startTxt);
            ApplySlicedSprite(startChallengeBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(startTxt, 42, 28, singleLine: true);

            var backHomeBtn = CreateButton(
                "BackHomeBtn",
                bottomCtas.transform,
                "◆  Quay Lại Trang Chính  ◆",
                Color.white,
                EspressoBrown,
                woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite,
                out Text backTxt);
            ApplySlicedSprite(backHomeBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(backTxt, 40, 28, singleLine: true);

            var so = new SerializedObject(view);
            so.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            so.FindProperty("levelsTabPanel").objectReferenceValue = levelsPanel;
            so.FindProperty("shopTabPanel").objectReferenceValue = shopPanel;
            so.FindProperty("skinsTabPanel").objectReferenceValue = skinsPanel;
            so.FindProperty("levelsTabButton").objectReferenceValue = levelsTabBtn;
            so.FindProperty("shopTabButton").objectReferenceValue = shopTabBtn;
            so.FindProperty("skinsTabButton").objectReferenceValue = skinsTabBtn;
            so.FindProperty("crabCoinsHeaderText").objectReferenceValue = crabHeader;
            so.FindProperty("activeTabSprite").objectReferenceValue = woodUi.ButtonGold;
            so.FindProperty("inactiveTabSprite").objectReferenceValue = woodUi.CardCream;
            so.FindProperty("startChallengeButton").objectReferenceValue = startChallengeBtn;
            so.FindProperty("backHomeButton").objectReferenceValue = backHomeBtn;

            AssignArray(so.FindProperty("levelButtons"), levelBtns);
            AssignArray(so.FindProperty("levelLabels"), levelLbls);
            AssignArray(so.FindProperty("levelStarLabels"), starLbls);
            AssignArray(so.FindProperty("buyBoosterButtons"), buyBtns);
            AssignArray(so.FindProperty("boosterPriceTexts"), priceTxts);
            so.FindProperty("starterPackButton").objectReferenceValue = starterBtn;
            so.FindProperty("starterPackText").objectReferenceValue = starterTxt;
            so.FindProperty("survivalBundleButton").objectReferenceValue = survivalBtn;
            so.FindProperty("survivalBundleText").objectReferenceValue = survivalTxt;
            so.FindProperty("dynamicPricingTag").objectReferenceValue = dynTag;
            so.FindProperty("dynamicPricingText").objectReferenceValue = dynTxt;
            AssignArray(so.FindProperty("skinButtons"), skinBtns);
            AssignArray(so.FindProperty("skinStatusTexts"), skinTxts);
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(true);
        }

        private static void BuildHomeScreenUi(Transform canvasTransform, Sprite whiteSprite, WoodUiSprites woodUi)
        {
            Sprite loadingBg = LoadMockupSprite("Loading screen.png");
            Sprite logoSprite = LoadMockupSprite("OTTERSHI.png");
            Sprite homeSceneArt = LoadMockupSprite("Ini.png") ?? LoadMockupSprite("ground.png");
            Sprite recipeIconSprite = LoadMockupSprite("image 1.png");
            Sprite starFilledSprite = LoadMockupSprite("star filled 3.png");
            Sprite hint1Sprite = LoadMockupSprite("Hint 1.png");
            Dictionary<string, Sprite> trashSprites = LoadSpriteMap(TrashSpritesDir);
            Sprite binClose = ResolveSpriteByName(trashSprites, "bin_close.png") ?? LoadMockupSprite("heart.png");

            var controllerGo = CreateUiObject("HomeScreenView", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var view = controllerGo.AddComponent<HomeScreenView>();

            // 1. Loading Panel (keeps Loading screen.png illustration + crisp wood-themed Skip & Bar)
            var loadingPanel = CreateUiPanel("LoadingPanel", controllerGo.transform, loadingBg != null ? Color.white : ColorSushiPalette.DarkTeal, loadingBg != null ? loadingBg : whiteSprite);
            StretchFull(loadingPanel.GetComponent<RectTransform>());
            var loadingSafe = CreateSafeAreaContainer(loadingPanel.transform);
            if (loadingBg == null && logoSprite != null)
            {
                var logo = CreateUiPanel("Logo", loadingSafe, Color.white, logoSprite).GetComponent<Image>();
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                SetAnchoredRect(logo.rectTransform, new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.72f));
            }

            var barBg = CreateUiPanel("LoadingBarBg", loadingPanel.transform, loadingBg != null ? new Color(0f, 0f, 0f, 0f) : new Color(0f, 0f, 0f, 0.35f), whiteSprite);
            barBg.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(barBg.GetComponent<RectTransform>(), new Vector2(0.065f, 0.508f), new Vector2(0.935f, 0.542f));
            var barFill = CreateUiPanel("LoadingBarFill", barBg.transform, new Color(0.961f, 0.651f, 0.137f, 1f), whiteSprite).GetComponent<Image>();
            StretchFull(barFill.rectTransform);
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 0f;
            barFill.raycastTarget = false;

            var skipLoadBtn = CreateButton(
                "SkipLoadingBtn",
                loadingSafe,
                "Bỏ Qua ▶",
                Color.white,
                EspressoBrown,
                woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite,
                out Text skipLoadTxt);
            ApplySlicedSprite(skipLoadBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(skipLoadTxt, 38, 28, singleLine: true);
            SetAnchoredRect(skipLoadBtn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.905f), new Vector2(0.965f, 0.976f));

            // 2. Homepage Panel — Japanese Wooden Menu Board (#006B7B outer rim + WoodBoard + Hero Art + Honey/Peach CTAs)
            var homePanel = CreateUiPanel("HomePanel", controllerGo.transform, ColorSushiPalette.DarkTeal, whiteSprite);
            StretchFull(homePanel.GetComponent<RectTransform>());
            var homeSafe = CreateSafeAreaContainer(homePanel.transform);

            var homeBoard = CreateUiPanel("WoodBoard", homeSafe, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(homeBoard.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            homeBoard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(homeBoard.GetComponent<RectTransform>(), new Vector2(0.022f, 0.014f), new Vector2(0.978f, 0.986f));
            AddBoardHangingHole(homeBoard.transform, woodUi.HangingHole ?? whiteSprite);

            var homeTitleBanner = CreateUiPanel("TitleBanner", homeBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(homeTitleBanner.GetComponent<Image>(), woodUi.CardCream, Color.white);
            homeTitleBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(homeTitleBanner.GetComponent<RectTransform>(), new Vector2(0.038f, 0.880f), new Vector2(0.962f, 0.954f));
            var homeTitleTxt = CreateText("Title", homeTitleBanner.transform, "◆  OTTERSHI: SUSHI EMERGENCY  ◆", 48, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 30, singleLine: true);
            StretchWithPadding(homeTitleTxt.rectTransform, 24f, 10f);

            var homeSubPill = CreateUiPanel("SubHeaderPill", homeBoard.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(homeSubPill.GetComponent<Image>(), woodUi.SubHeaderWood, Color.white);
            homeSubPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(homeSubPill.GetComponent<RectTransform>(), new Vector2(0.10f, 0.818f), new Vector2(0.90f, 0.872f));
            var homeSubTxt = CreateText("SubTitle", homeSubPill.transform, "TIỆM SUSHI BĂNG CHUYỀN", 38, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            StretchWithPadding(homeSubTxt.rectTransform, 22f, 8f);

            var heroTray = CreateUiPanel("HeroTray", homeBoard.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(heroTray.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            heroTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(heroTray.GetComponent<RectTransform>(), new Vector2(0.042f, 0.280f), new Vector2(0.958f, 0.806f));

            var heroArt = CreateUiPanel("HeroArt", heroTray.transform, Color.white, homeSceneArt != null ? homeSceneArt : whiteSprite).GetComponent<Image>();
            heroArt.preserveAspect = true;
            heroArt.raycastTarget = false;
            SetAnchoredRect(heroArt.rectTransform, new Vector2(0.03f, 0.165f), new Vector2(0.97f, 0.975f));

            var heroRibbon = CreateUiPanel("HeroRibbon", heroTray.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(heroRibbon.GetComponent<Image>(), woodUi.CardCream, Color.white);
            heroRibbon.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(heroRibbon.GetComponent<RectTransform>(), new Vector2(0.06f, 0.025f), new Vector2(0.94f, 0.148f));
            var heroRibbonTxt = CreateText("HeroRibbonText", heroRibbon.transform, "◆  BẢO VỆ TIỆM SUSHI CỦA ÔNG  ◆", 34, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 26, singleLine: true);
            StretchWithPadding(heroRibbonTxt.rectTransform, 22f, 8f);

            // Keep MenuStack directly under SafeArea so PlayMode path "SafeArea/MenuStack/..." remains exact
            var menuStack = CreateUiObject("MenuStack", homeSafe);
            SetAnchoredRect(menuStack.GetComponent<RectTransform>(), new Vector2(0.068f, 0.038f), new Vector2(0.932f, 0.268f));
            var menuLayout = menuStack.AddComponent<VerticalLayoutGroup>();
            menuLayout.padding = new RectOffset(4, 4, 4, 4);
            menuLayout.spacing = 16f;
            menuLayout.childAlignment = TextAnchor.LowerCenter;
            menuLayout.childControlWidth = true;
            menuLayout.childControlHeight = true;
            menuLayout.childForceExpandWidth = true;
            menuLayout.childForceExpandHeight = true;

            var playBtn = CreateButton(
                "LetsCookButton",
                menuStack.transform,
                "◆  Bắt Đầu Chơi  ◆",
                Color.white,
                EspressoBrown,
                woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite,
                out Text playTxt);
            ApplySlicedSprite(playBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(playTxt, 44, 30, singleLine: true);
            var playLe = playBtn.gameObject.AddComponent<LayoutElement>();
            playLe.flexibleHeight = 1.08f;

            var instructBtn = CreateButton(
                "InstructionsButton",
                menuStack.transform,
                "◆  Hướng Dẫn Chơi  ◆",
                Color.white,
                EspressoBrown,
                woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite,
                out Text instTxt);
            ApplySlicedSprite(instructBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(instTxt, 42, 28, singleLine: true);
            var instLe = instructBtn.gameObject.AddComponent<LayoutElement>();
            instLe.flexibleHeight = 0.96f;
            if (recipeIconSprite != null)
            {
                var rIcon = CreateUiPanel("BookIcon", instructBtn.transform, Color.white, recipeIconSprite).GetComponent<Image>();
                rIcon.preserveAspect = true;
                rIcon.raycastTarget = false;
                SetAnchoredRect(rIcon.rectTransform, new Vector2(0.05f, 0.16f), new Vector2(0.16f, 0.84f));
                StretchWithPadding(instTxt.rectTransform, 16f, 8f, new Vector2(0.15f, 0f), new Vector2(0.97f, 1f));
            }
            homePanel.SetActive(false);

            // 3. Instructions Popup — Wooden Board + 3 Cream Step Cards + Honey-Gold Close CTA
            var instructPopup = CreateUiPanel("InstructPopup", controllerGo.transform, new Color(0f, 0f, 0f, 0.72f), whiteSprite);
            StretchFull(instructPopup.GetComponent<RectTransform>());
            var instSafe = CreateSafeAreaContainer(instructPopup.transform);

            var instBoard = CreateUiPanel("InstructCard", instSafe, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(instBoard.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            SetAnchoredRect(instBoard.GetComponent<RectTransform>(), new Vector2(0.022f, 0.014f), new Vector2(0.978f, 0.986f));
            AddBoardHangingHole(instBoard.transform, woodUi.HangingHole ?? whiteSprite);

            var instTitleBanner = CreateUiPanel("InstructTitleBanner", instBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(instTitleBanner.GetComponent<Image>(), woodUi.CardCream, Color.white);
            instTitleBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(instTitleBanner.GetComponent<RectTransform>(), new Vector2(0.042f, 0.880f), new Vector2(0.958f, 0.954f));
            var instHeader = CreateText("InstructTitle", instTitleBanner.transform, "◆  HƯỚNG DẪN 3 BƯỚC  ◆", 48, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 30, singleLine: true);
            StretchWithPadding(instHeader.rectTransform, 22f, 10f);

            var stepsTray = CreateUiPanel("StepsTray", instBoard.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(stepsTray.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            stepsTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(stepsTray.GetComponent<RectTransform>(), new Vector2(0.042f, 0.148f), new Vector2(0.958f, 0.862f));
            var stepsLayout = stepsTray.AddComponent<VerticalLayoutGroup>();
            stepsLayout.padding = new RectOffset(18, 18, 18, 18);
            stepsLayout.spacing = 16f;
            stepsLayout.childAlignment = TextAnchor.UpperCenter;
            stepsLayout.childControlWidth = true;
            stepsLayout.childControlHeight = true;
            stepsLayout.childForceExpandWidth = true;
            stepsLayout.childForceExpandHeight = true;

            (Sprite icon, string title, string desc)[] steps =
            {
                (binClose, "1. Vuốt Rác Vào Thùng", "Đĩa mốc C1–C3, dị vật và Bom 8s vuốt vào Thùng Rác góc phải (ném trượt -50 Vệ Sinh)."),
                (starFilledSprite, "2. Kéo Đĩa Ghép 2★ – 3★", "Kéo đĩa ngon xuống Bàn Order: gộp 2 đĩa → 2★, 3 đĩa → 3★ để trả đúng đơn."),
                (hint1Sprite, "3. Bấm Booster Khi Nguy Cấp", "Dùng Kính Lúp, Đảo Chiều, Đóng Băng 5s hoặc Bếp Trưởng Otty dọn đĩa hỏng.")
            };

            for (int s = 0; s < steps.Length; s++)
            {
                var stepCard = CreateUiPanel($"StepCard_{s + 1}", stepsTray.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
                ApplySlicedSprite(stepCard.GetComponent<Image>(), woodUi.CardCream, Color.white);
                stepCard.GetComponent<Image>().raycastTarget = false;
                var stepLe = stepCard.AddComponent<LayoutElement>();
                stepLe.flexibleHeight = 1f;

                if (steps[s].icon != null)
                {
                    var sIcon = CreateUiPanel("StepIcon", stepCard.transform, Color.white, steps[s].icon).GetComponent<Image>();
                    sIcon.preserveAspect = true;
                    sIcon.raycastTarget = false;
                    SetAnchoredRect(sIcon.rectTransform, new Vector2(0.03f, 0.16f), new Vector2(0.20f, 0.84f));
                }

                var sTitle = CreateText("StepTitle", stepCard.transform, steps[s].title, 38, ColorSushiPalette.DeepMaroon, TextAnchor.LowerLeft, minFontSize: 28, singleLine: false);
                StretchWithPadding(sTitle.rectTransform, 14f, 4f, new Vector2(0.21f, 0.62f), new Vector2(0.97f, 0.94f));

                var sDesc = CreateText("StepDesc", stepCard.transform, steps[s].desc, 34, EspressoBrown, TextAnchor.UpperLeft, minFontSize: 26, singleLine: false);
                StretchWithPadding(sDesc.rectTransform, 14f, 6f, new Vector2(0.21f, 0.06f), new Vector2(0.97f, 0.60f));
            }

            // Keep CloseInstructButton directly under SafeArea so PlayMode path "SafeArea/CloseInstructButton" stays exact
            var closeInstBtn = CreateButton(
                "CloseInstructButton",
                instSafe,
                "◆  Đã Hiểu!  ◆",
                Color.white,
                EspressoBrown,
                woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite,
                out Text closeInstTxt);
            ApplySlicedSprite(closeInstBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(closeInstTxt, 44, 30, singleLine: true);
            SetAnchoredRect(closeInstBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.044f), new Vector2(0.92f, 0.132f));
            instructPopup.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("loadingPanel").objectReferenceValue = loadingPanel;
            so.FindProperty("homePanel").objectReferenceValue = homePanel;
            so.FindProperty("instructPopup").objectReferenceValue = instructPopup;
            so.FindProperty("loadingProgressFill").objectReferenceValue = barFill;
            so.FindProperty("loadingSkipButton").objectReferenceValue = skipLoadBtn;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("instructButton").objectReferenceValue = instructBtn;
            so.FindProperty("closeInstructButton").objectReferenceValue = closeInstBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildIntroCutsceneUi(Transform canvasTransform, Sprite whiteSprite, WoodUiSprites woodUi)
        {
            Sprite iniSprite = LoadMockupSprite("Ini.png");
            Sprite ottySweat = LoadMockupSprite("image 8.png");
            Sprite ottyNeutral = LoadMockupSprite("gif 1.png");
            Sprite ottyHappy = LoadMockupSprite("image 7.png");

            var controllerGo = CreateUiObject("IntroCutsceneView", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var view = controllerGo.AddComponent<IntroCutsceneView>();

            var panelRoot = CreateUiPanel("IntroPanel", controllerGo.transform, ColorSushiPalette.DarkTeal, whiteSprite);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            var safeRoot = CreateSafeAreaContainer(panelRoot.transform);

            var woodBoard = CreateUiPanel("WoodBoard", safeRoot, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(woodBoard.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            woodBoard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(woodBoard.GetComponent<RectTransform>(), new Vector2(0.022f, 0.014f), new Vector2(0.978f, 0.986f));
            AddBoardHangingHole(woodBoard.transform, woodUi.HangingHole ?? whiteSprite);

            var gameHeader = CreateUiPanel("HeaderBanner", woodBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(gameHeader.GetComponent<Image>(), woodUi.CardCream, Color.white);
            gameHeader.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(gameHeader.GetComponent<RectTransform>(), new Vector2(0.038f, 0.880f), new Vector2(0.672f, 0.954f));
            var gameHeaderTxt = CreateText("HeaderTitle", gameHeader.transform, "OTTERSHI: SUSHI EMERGENCY", 44, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: false);
            StretchWithPadding(gameHeaderTxt.rectTransform, 20f, 8f);

            var titleBanner = CreateUiPanel("SceneTitleBanner", woodBoard.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(titleBanner.GetComponent<Image>(), woodUi.SubHeaderWood, Color.white);
            titleBanner.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(titleBanner.GetComponent<RectTransform>(), new Vector2(0.038f, 0.816f), new Vector2(0.962f, 0.870f));
            var title = CreateText("SceneTitle", titleBanner.transform, "1. Ký Ức Tiệm Sushi Hoàng Kim", 40, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            StretchWithPadding(title.rectTransform, 22f, 8f);

            var illusTray = CreateUiPanel("IllustrationTray", woodBoard.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(illusTray.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            illusTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(illusTray.GetComponent<RectTransform>(), new Vector2(0.038f, 0.345f), new Vector2(0.962f, 0.804f));

            var illus = CreateUiPanel("Illustration", illusTray.transform, Color.white, iniSprite != null ? iniSprite : whiteSprite).GetComponent<Image>();
            illus.preserveAspect = true;
            illus.raycastTarget = false;
            SetAnchoredRect(illus.rectTransform, new Vector2(0.04f, 0.175f), new Vector2(0.96f, 0.975f));

            var chapterBadge = CreateUiPanel("ChapterBadge", illusTray.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(chapterBadge.GetComponent<Image>(), woodUi.CardCream, Color.white);
            chapterBadge.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(chapterBadge.GetComponent<RectTransform>(), new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.155f));
            var chapterTxt = CreateText("ChapterBadgeText", chapterBadge.transform, "◆  CÂU CHUYỆN MỞ ĐẦU  ◆", 34, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 26, singleLine: true);
            StretchWithPadding(chapterTxt.rectTransform, 24f, 8f);

            var dialogueBox = CreateUiPanel("DialogueBox", woodBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(dialogueBox.GetComponent<Image>(), woodUi.CardCream, Color.white);
            dialogueBox.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(dialogueBox.GetComponent<RectTransform>(), new Vector2(0.038f, 0.118f), new Vector2(0.962f, 0.332f));
            var dialogue = CreateText("DialogueText", dialogueBox.transform, "", 40, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: false);
            StretchWithPadding(dialogue.rectTransform, 28f, 14f);

            var progressCard = CreateUiPanel("ProgressBg", woodBoard.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(progressCard.GetComponent<Image>(), woodUi.CardCream, Color.white);
            progressCard.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(progressCard.GetComponent<RectTransform>(), new Vector2(0.038f, 0.032f), new Vector2(0.758f, 0.102f));
            var progressFill = CreateUiPanel("ProgressFill", progressCard.transform, new Color(0.961f, 0.651f, 0.137f, 1f), whiteSprite).GetComponent<Image>();
            StretchWithPadding(progressFill.rectTransform, 8f, 8f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;
            progressFill.raycastTarget = false;

            var timerPill = CreateUiPanel("TimerPill", woodBoard.transform, Color.white, woodUi.SubHeaderWood != null ? woodUi.SubHeaderWood : whiteSprite);
            ApplySlicedSprite(timerPill.GetComponent<Image>(), woodUi.SubHeaderWood, Color.white);
            timerPill.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(timerPill.GetComponent<RectTransform>(), new Vector2(0.772f, 0.032f), new Vector2(0.962f, 0.102f));
            var timerText = CreateText("TimerText", timerPill.transform, "15s", 36, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            StretchWithPadding(timerText.rectTransform, 14f, 8f);

            // Keep SkipButton directly under SafeArea so PlayMode path "IntroPanel/SafeArea/SkipButton" stays exact
            var skipBtn = CreateButton(
                "SkipButton",
                safeRoot,
                "Bỏ Qua ▶",
                Color.white,
                EspressoBrown,
                woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite,
                out Text skipTxt);
            ApplySlicedSprite(skipBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(skipTxt, 38, 28, singleLine: true);
            SetAnchoredRect(skipBtn.GetComponent<RectTransform>(), new Vector2(0.676f, 0.870f), new Vector2(0.942f, 0.940f));

            var so = new SerializedObject(view);
            so.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            so.FindProperty("backdropImage").objectReferenceValue = woodBoard.GetComponent<Image>();
            so.FindProperty("illustrationImage").objectReferenceValue = illus;
            so.FindProperty("progressFillImage").objectReferenceValue = progressFill;
            so.FindProperty("sceneTitleText").objectReferenceValue = title;
            so.FindProperty("dialogueText").objectReferenceValue = dialogue;
            so.FindProperty("timerText").objectReferenceValue = timerText;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            Sprite[] beatSprites = { iniSprite, ottySweat ?? iniSprite, ottyNeutral ?? iniSprite, ottyHappy ?? iniSprite };
            AssignArray(so.FindProperty("sceneSprites"), beatSprites);
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static void BuildPausePopupUi(Transform canvasTransform, Sprite whiteSprite, WoodUiSprites woodUi)
        {
            var controllerGo = CreateUiObject("PausePopup", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var popup = controllerGo.AddComponent<PausePopup>();

            var panelRoot = CreateUiPanel("PausePanel", controllerGo.transform, new Color(0f, 0f, 0f, 0.72f), whiteSprite);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            var safeRoot = CreateSafeAreaContainer(panelRoot.transform);

            var card = CreateUiPanel("PauseCard", safeRoot, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(card.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            SetAnchoredRect(card.GetComponent<RectTransform>(), new Vector2(0.055f, 0.21f), new Vector2(0.945f, 0.79f));
            var cardLayout = card.AddComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(36, 36, 40, 36);
            cardLayout.spacing = 18f;
            cardLayout.childAlignment = TextAnchor.MiddleCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = true;

            var titleBanner = CreateUiPanel("PauseTitleBanner", card.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(titleBanner.GetComponent<Image>(), woodUi.CardCream, Color.white);
            titleBanner.GetComponent<Image>().raycastTarget = false;
            titleBanner.AddComponent<LayoutElement>().flexibleHeight = 0.92f;
            var title = CreateText("PauseTitle", titleBanner.transform, "TẠM DỪNG - MÀN 1", 48, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 30, singleLine: true);
            StretchWithPadding(title.rectTransform, 24f, 10f);

            var resumeBtn = CreateButton("ResumeButton", card.transform, "◆  Tiếp Tục Chơi  ◆", Color.white, EspressoBrown, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite, out Text resumeTxt);
            ApplySlicedSprite(resumeBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(resumeTxt, 42, 28, singleLine: true);
            resumeBtn.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var restartBtn = CreateButton("RestartButton", card.transform, "◆  Chơi Lại Màn  ◆", Color.white, EspressoBrown, woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite, out Text restartTxt);
            ApplySlicedSprite(restartBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(restartTxt, 42, 28, singleLine: true);
            restartBtn.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var selectBtn = CreateButton("LevelSelectButton", card.transform, "◆  Bảng Chọn Màn  ◆", Color.white, EspressoBrown, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite, out Text menuTxt);
            ApplySlicedSprite(selectBtn.GetComponent<Image>(), woodUi.CardCream, Color.white);
            ConfigureTextScale(menuTxt, 42, 28, singleLine: true);
            selectBtn.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var so = new SerializedObject(popup);
            so.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            so.FindProperty("levelTitleText").objectReferenceValue = title;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("levelSelectButton").objectReferenceValue = selectBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static void BuildResultPopupUi(Transform canvasTransform, Sprite whiteSprite, WoodUiSprites woodUi)
        {
            Sprite endWinSprite = LoadMockupSprite("End - Win.png");
            Sprite endLoseSprite = LoadMockupSprite("End - Lose.png");
            Sprite starFilledSprite = LoadMockupSprite("star filled 3.png");
            Sprite keepTryingSprite = LoadMockupSprite("keep trying, chef __.png");

            var controllerGo = CreateUiObject("ResultPopup", canvasTransform);
            StretchFull(controllerGo.GetComponent<RectTransform>());
            var popup = controllerGo.AddComponent<ResultPopup>();

            var panelRoot = CreateUiPanel("ResultPanel", controllerGo.transform, endWinSprite != null ? Color.white : new Color(0f, 0f, 0f, 0.75f), endWinSprite != null ? endWinSprite : whiteSprite);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            var safeRoot = CreateSafeAreaContainer(panelRoot.transform);

            var card = CreateUiPanel("ResultCard", safeRoot, Color.white, woodUi.WoodBoard != null ? woodUi.WoodBoard : whiteSprite);
            ApplySlicedSprite(card.GetComponent<Image>(), woodUi.WoodBoard, Color.white);
            SetAnchoredRect(card.GetComponent<RectTransform>(), new Vector2(0.038f, 0.21f), new Vector2(0.962f, 0.89f));
            AddBoardHangingHole(card.transform, woodUi.HangingHole ?? whiteSprite);

            var header = CreateUiPanel("HeaderBanner", card.transform, Color.white, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite);
            ApplySlicedSprite(header.GetComponent<Image>(), woodUi.CardCream, Color.white);
            header.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(header.GetComponent<RectTransform>(), new Vector2(0.045f, 0.838f), new Vector2(0.955f, 0.946f));
            var title = CreateText("ResultTitle", header.transform, "HOÀN THÀNH MÀN 1!", 50, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 30, singleLine: true);
            StretchWithPadding(title.rectTransform, 24f, 8f);

            var keepTryingGo = CreateUiPanel("KeepTryingBanner", card.transform, Color.white, keepTryingSprite != null ? keepTryingSprite : whiteSprite);
            keepTryingGo.GetComponent<Image>().preserveAspect = true;
            keepTryingGo.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(keepTryingGo.GetComponent<RectTransform>(), new Vector2(0.08f, 0.675f), new Vector2(0.92f, 0.822f));
            keepTryingGo.SetActive(false);

            var starsRow = CreateUiObject("StarsRow", card.transform);
            SetAnchoredRect(starsRow.GetComponent<RectTransform>(), new Vector2(0.14f, 0.675f), new Vector2(0.86f, 0.822f));
            var starsLayout = starsRow.AddComponent<HorizontalLayoutGroup>();
            starsLayout.spacing = 20f;
            starsLayout.childAlignment = TextAnchor.MiddleCenter;
            starsLayout.childControlWidth = true;
            starsLayout.childControlHeight = true;
            starsLayout.childForceExpandWidth = true;
            starsLayout.childForceExpandHeight = true;

            var stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starImg = CreateUiPanel($"Star_{i}", starsRow.transform, starFilledSprite != null ? Color.white : ColorSushiPalette.VibrantOrange, starFilledSprite != null ? starFilledSprite : whiteSprite).GetComponent<Image>();
                starImg.preserveAspect = true;
                starImg.raycastTarget = false;
                stars[i] = starImg;
            }

            var statsTray = CreateUiPanel("StatsTray", card.transform, Color.white, woodUi.TrayCream != null ? woodUi.TrayCream : whiteSprite);
            ApplySlicedSprite(statsTray.GetComponent<Image>(), woodUi.TrayCream, Color.white);
            statsTray.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(statsTray.GetComponent<RectTransform>(), new Vector2(0.045f, 0.210f), new Vector2(0.955f, 0.655f));

            var statsStack = CreateUiObject("StatsStack", statsTray.transform);
            SetAnchoredRect(statsStack.GetComponent<RectTransform>(), new Vector2(0.03f, 0.28f), new Vector2(0.97f, 0.96f));
            var statsLayout = statsStack.AddComponent<VerticalLayoutGroup>();
            statsLayout.padding = new RectOffset(16, 16, 6, 6);
            statsLayout.spacing = 8f;
            statsLayout.childAlignment = TextAnchor.MiddleCenter;
            statsLayout.childControlWidth = true;
            statsLayout.childControlHeight = true;
            statsLayout.childForceExpandWidth = true;
            statsLayout.childForceExpandHeight = true;

            var scoreTxt = CreateText("ScoreText", statsStack.transform, "ĐIỂM SỐ: 0", 42, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            var accTxt = CreateText("AccuracyText", statsStack.transform, "CHÍNH XÁC: 100.0%", 38, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            var hygTxt = CreateText("HygieneText", statsStack.transform, "VỆ SINH: 500", 38, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);

            var crabRow = CreateUiPanel("CrabCoinsRow", statsTray.transform, Color.white, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite);
            ApplySlicedSprite(crabRow.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            crabRow.GetComponent<Image>().raycastTarget = false;
            SetAnchoredRect(crabRow.GetComponent<RectTransform>(), new Vector2(0.06f, 0.045f), new Vector2(0.94f, 0.260f));
            var crabTxt = CreateText("CrabCoinsText", crabRow.transform, "+0 ĐỒNG CUA", 40, EspressoBrown, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: true);
            StretchWithPadding(crabTxt.rectTransform, 22f, 8f);

            // Uniform 3-button bottom row in warm Japanese wooden menu theme
            var btnsRow = CreateUiObject("ButtonsRow", card.transform);
            SetAnchoredRect(btnsRow.GetComponent<RectTransform>(), new Vector2(0.045f, 0.036f), new Vector2(0.955f, 0.184f));
            var btnsLayout = btnsRow.AddComponent<HorizontalLayoutGroup>();
            btnsLayout.spacing = 12f;
            btnsLayout.childAlignment = TextAnchor.MiddleCenter;
            btnsLayout.childControlWidth = true;
            btnsLayout.childControlHeight = true;
            btnsLayout.childForceExpandWidth = true;
            btnsLayout.childForceExpandHeight = true;

            var retryBtn = CreateButton("RetryButton", btnsRow.transform, "Chơi Lại", Color.white, EspressoBrown, woodUi.ButtonPeach != null ? woodUi.ButtonPeach : whiteSprite, out Text retryTxt);
            ApplySlicedSprite(retryBtn.GetComponent<Image>(), woodUi.ButtonPeach, Color.white);
            ConfigureTextScale(retryTxt, 38, 26, singleLine: false);

            var nextBtn = CreateButton("NextButton", btnsRow.transform, "Màn Tiếp ▶", Color.white, EspressoBrown, woodUi.ButtonGold != null ? woodUi.ButtonGold : whiteSprite, out Text nextTxt);
            ApplySlicedSprite(nextBtn.GetComponent<Image>(), woodUi.ButtonGold, Color.white);
            ConfigureTextScale(nextTxt, 38, 26, singleLine: false);

            var selectBtn = CreateButton("LevelSelectButton", btnsRow.transform, "Chọn Màn", Color.white, EspressoBrown, woodUi.CardCream != null ? woodUi.CardCream : whiteSprite, out Text selTxt);
            ApplySlicedSprite(selectBtn.GetComponent<Image>(), woodUi.CardCream, Color.white);
            ConfigureTextScale(selTxt, 38, 26, singleLine: false);

            var so = new SerializedObject(popup);
            so.FindProperty("panelRoot").objectReferenceValue = panelRoot;
            so.FindProperty("headerBannerImage").objectReferenceValue = header.GetComponent<Image>();
            so.FindProperty("resultBackdropImage").objectReferenceValue = panelRoot.GetComponent<Image>();
            so.FindProperty("winBackdropSprite").objectReferenceValue = endWinSprite;
            so.FindProperty("loseBackdropSprite").objectReferenceValue = endLoseSprite;
            so.FindProperty("keepTryingBanner").objectReferenceValue = keepTryingGo;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("scoreText").objectReferenceValue = scoreTxt;
            so.FindProperty("accuracyText").objectReferenceValue = accTxt;
            so.FindProperty("hygieneText").objectReferenceValue = hygTxt;
            so.FindProperty("crabCoinsText").objectReferenceValue = crabTxt;
            AssignArray(so.FindProperty("starIcons"), stars);
            so.FindProperty("retryButton").objectReferenceValue = retryBtn;
            so.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
            so.FindProperty("levelSelectButton").objectReferenceValue = selectBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static void VerifyZeroMissingScripts(Scene scene)
        {
            int missing = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                missing += CountMissingRecursive(root);
            }

            if (missing > 0)
            {
                throw new InvalidOperationException($"[OttershiProjectSetupBuilder] Found {missing} missing script(s) in {ScenePath}.");
            }
        }

        private static int CountMissingRecursive(GameObject go)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            foreach (Transform child in go.transform)
            {
                count += CountMissingRecursive(child.gameObject);
            }

            return count;
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static Sprite LoadLargestSpriteAtPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            Sprite best = null;
            float bestArea = -1f;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite candidate)
                {
                    float area = candidate.rect.width * candidate.rect.height;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        best = candidate;
                    }
                }
            }

            return best != null ? best : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Dictionary<string, Sprite> LoadSpriteMap(string folder)
        {
            var map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileName(path);
                if (map.ContainsKey(fileName))
                {
                    continue;
                }

                Sprite s = LoadLargestSpriteAtPath(path);
                if (s != null)
                {
                    map[fileName] = s;
                    map[Path.GetFileNameWithoutExtension(path)] = s;
                }
            }

            return map;
        }

        private static List<Sprite> LoadAllSpritesInFolder(string folder)
        {
            var list = new List<Sprite>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!seenPaths.Add(path))
                {
                    continue;
                }

                Sprite s = LoadLargestSpriteAtPath(path);
                if (s != null)
                {
                    list.Add(s);
                }
            }

            return list;
        }

        private static Sprite LoadFirstSpriteInFolder(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Sprite s = LoadLargestSpriteAtPath(path);
                if (s != null)
                {
                    return s;
                }
            }

            return null;
        }

        private static Sprite ResolveSpriteByName(Dictionary<string, Sprite> map, string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            if (map.TryGetValue(fileName, out Sprite exact))
            {
                return exact;
            }

            string noExt = Path.GetFileNameWithoutExtension(fileName);
            if (map.TryGetValue(noExt, out Sprite byBase))
            {
                return byBase;
            }

            // Fallback prefix match in case OS encoding differs on non-ASCII characters
            string prefix = noExt.Length >= 5 ? noExt.Substring(0, 5) : noExt;
            foreach (KeyValuePair<string, Sprite> kv in map)
            {
                if (kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return kv.Value;
                }
            }

            return null;
        }

        private static readonly HashSet<string> s_NineSliceMockups = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Box.png",
            "Box 2.png",
            "Box name.png",
            "Name box 2.png",
            "Earn box.png",
            "Next box.png",
            "Restart box.png",
            "Vector 20.png",
            "instruct.png",
            "Homepage.png",
            "Let's cook.png",
            "Menu button.png",
            "Resume.png",
            "Restart.png"
        };

        private static void ConfigureMockupSprites()
        {
            if (!Directory.Exists(MockupDir))
            {
                return;
            }

            string[] files = Directory.GetFiles(MockupDir, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null)
                {
                    continue;
                }

                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (ti.spriteImportMode != SpriteImportMode.Single)
                {
                    ti.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (!ti.alphaIsTransparency)
                {
                    ti.alphaIsTransparency = true;
                    dirty = true;
                }
                if (ti.mipmapEnabled)
                {
                    ti.mipmapEnabled = false;
                    dirty = true;
                }

                string fileName = Path.GetFileName(assetPath);
                if (s_NineSliceMockups.Contains(fileName))
                {
                    ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                    int bx = Mathf.Clamp(Mathf.RoundToInt(w * 0.14f), 8, Mathf.Max(8, w / 3));
                    int by = Mathf.Clamp(Mathf.RoundToInt(h * 0.18f), 8, Mathf.Max(8, h / 3));
                    var targetBorder = new Vector4(bx, by, bx, by);
                    if (ti.spriteBorder != targetBorder)
                    {
                        ti.spriteBorder = targetBorder;
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    ti.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadMockupSprite(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            Sprite direct = LoadLargestSpriteAtPath($"{MockupDir}/{fileName}");
            if (direct != null)
            {
                return direct;
            }

            Dictionary<string, Sprite> map = LoadSpriteMap(MockupDir);
            return ResolveSpriteByName(map, fileName);
        }

        private static void ApplySlicedSprite(Image img, Sprite sprite, Color tint)
        {
            if (img == null)
            {
                return;
            }

            img.sprite = sprite;
            img.color = tint;
            img.type = (sprite != null && sprite.border != Vector4.zero)
                ? Image.Type.Sliced
                : Image.Type.Simple;
        }

        private static void EnsureUiFontImported()
        {
            if (File.Exists(UiFontPath))
            {
                AssetDatabase.ImportAsset(UiFontPath, ImportAssetOptions.ForceSynchronousImport);
                s_DefaultFont = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            }
        }

        private static Font ResolveUiFont()
        {
            if (s_DefaultFont != null)
            {
                return s_DefaultFont;
            }

            if (File.Exists(UiFontPath))
            {
                s_DefaultFont = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            }

            s_DefaultFont ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return s_DefaultFont;
        }

        private static Transform CreateSafeAreaContainer(Transform parent)
        {
            var go = CreateUiObject("SafeArea", parent);
            StretchFull(go.GetComponent<RectTransform>());
            go.AddComponent<SafeAreaFitter>();
            return go.transform;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateUiPanel(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = CreateUiObject(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static WoodUiSprites EnsureGeneratedWoodUiSprites()
        {
            return new WoodUiSprites
            {
                WoodBoard = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/WoodBoardFrame.png",
                    width: 256,
                    height: 256,
                    cornerRadius: 30f,
                    borderPx: 5.5f,
                    lipPx: 6f,
                    topColor: new Color(0.949f, 0.792f, 0.600f, 1f),    // #F2CA99
                    bottomColor: new Color(0.878f, 0.686f, 0.455f, 1f), // #E0AF74
                    sliceBorder: 36,
                    woodPlanks: true,
                    recessedTray: false),

                TrayCream = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/TrayCreamWarm.png",
                    width: 128,
                    height: 128,
                    cornerRadius: 20f,
                    borderPx: 4.5f,
                    lipPx: 0f,
                    topColor: new Color(0.988f, 0.918f, 0.784f, 1f),    // #FCEAC8
                    bottomColor: new Color(0.976f, 0.894f, 0.741f, 1f), // #F9E4BD
                    sliceBorder: 22,
                    woodPlanks: false,
                    recessedTray: true),

                CardCream = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/CardCreamLight.png",
                    width: 128,
                    height: 128,
                    cornerRadius: 20f,
                    borderPx: 4f,
                    lipPx: 4f,
                    topColor: new Color(1.000f, 0.969f, 0.882f, 1f),    // #FFF7E1
                    bottomColor: new Color(1.000f, 0.949f, 0.824f, 1f), // #FFF2D2
                    sliceBorder: 22,
                    woodPlanks: false,
                    recessedTray: false),

                ButtonGold = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/ButtonGoldCta.png",
                    width: 128,
                    height: 128,
                    cornerRadius: 20f,
                    borderPx: 4.5f,
                    lipPx: 5f,
                    topColor: new Color(1.000f, 0.776f, 0.243f, 1f),    // #FFC63E
                    bottomColor: new Color(0.961f, 0.651f, 0.137f, 1f), // #F5A623
                    sliceBorder: 22,
                    woodPlanks: false,
                    recessedTray: false),

                ButtonPeach = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/ButtonPeachSecondary.png",
                    width: 128,
                    height: 128,
                    cornerRadius: 20f,
                    borderPx: 4.5f,
                    lipPx: 4.5f,
                    topColor: new Color(0.988f, 0.784f, 0.635f, 1f),    // #FCC8A2
                    bottomColor: new Color(0.980f, 0.714f, 0.561f, 1f), // #FAB68F
                    sliceBorder: 22,
                    woodPlanks: false,
                    recessedTray: false),

                SubHeaderWood = GenerateRoundedCardSprite(
                    $"{GeneratedUiDir}/SubHeaderWoodPill.png",
                    width: 128,
                    height: 128,
                    cornerRadius: 20f,
                    borderPx: 4f,
                    lipPx: 3f,
                    topColor: new Color(0.918f, 0.725f, 0.494f, 1f),    // #EAB97E
                    bottomColor: new Color(0.863f, 0.624f, 0.369f, 1f), // #DC9F5E
                    sliceBorder: 22,
                    woodPlanks: false,
                    recessedTray: false),

                PlayTriangle = GeneratePlayTriangleSprite($"{GeneratedUiDir}/PlayTriangleGold.png"),
                HangingHole = GenerateHangingHoleSprite($"{GeneratedUiDir}/HangingHoleCircle.png")
            };
        }

        private static Sprite GenerateRoundedCardSprite(
            string assetPath,
            int width,
            int height,
            float cornerRadius,
            float borderPx,
            float lipPx,
            Color topColor,
            Color bottomColor,
            int sliceBorder,
            bool woodPlanks,
            bool recessedTray)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];

            float cx = width * 0.5f;
            float cy = height * 0.5f;
            float hx = width * 0.5f - 1.5f;
            float hy = height * 0.5f - 1.5f;

            float cyFace = cy + lipPx * 0.5f;
            float hyFace = hy - lipPx * 0.5f;
            float hxInner = hx - borderPx;
            float hyInner = hyFace - borderPx;
            float rInner = Mathf.Max(4f, cornerRadius - borderPx);

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f;
                float tVert = Mathf.Clamp01((py - (lipPx + borderPx)) / Mathf.Max(1f, height - lipPx - borderPx * 2f));
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float dOuter = SdfRoundedBox(px, py, cx, cy, hx, hy, cornerRadius);
                    float outerAlpha = Mathf.Clamp01(0.6f - dOuter);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float dFace = SdfRoundedBox(px, py, cx, cyFace, hx, hyFace, cornerRadius);
                    float dInner = SdfRoundedBox(px, py, cx, cyFace, hxInner, hyInner, rInner);

                    Color outerRingColor = (dFace > 0.2f && py < cy) ? LipDarkBrown : BorderBrown;
                    Color fill = Color.Lerp(bottomColor, topColor, tVert);

                    if (woodPlanks)
                    {
                        // Gentle vertical plank grain & subtle plank seams
                        float grain = Mathf.Sin(px * 0.24f) * 0.012f + Mathf.Sin(px * 0.09f + py * 0.015f) * 0.010f;
                        fill.r = Mathf.Clamp01(fill.r + grain);
                        fill.g = Mathf.Clamp01(fill.g + grain * 0.85f);
                        fill.b = Mathf.Clamp01(fill.b + grain * 0.65f);

                        float seam64 = Mathf.Abs((px % 64f) - 32f);
                        if (seam64 > 30.6f)
                        {
                            fill = Color.Lerp(fill, new Color(0.80f, 0.59f, 0.36f, 1f), 0.26f);
                        }
                    }

                    if (recessedTray)
                    {
                        // Subtle top inner inset shadow inside list tray
                        float topDist = (cyFace + hyInner) - py;
                        if (topDist >= 0f && topDist < 5f)
                        {
                            fill = Color.Lerp(fill, new Color(0.88f, 0.76f, 0.57f, 1f), (1f - topDist / 5f) * 0.35f);
                        }
                    }
                    else
                    {
                        // Subtle crisp top highlight bevel inside raised cards & buttons
                        float topDist = (cyFace + hyInner) - py;
                        if (topDist >= 0f && topDist < 3.5f)
                        {
                            fill = Color.Lerp(fill, Color.white, (1f - topDist / 3.5f) * 0.38f);
                        }
                    }

                    float innerBlend = Mathf.Clamp01(0.5f - dInner);
                    Color finalRgb = Color.Lerp(outerRingColor, fill, innerBlend);
                    finalRgb.a = outerAlpha;
                    pixels[y * width + x] = finalRgb;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return SaveAndImportGeneratedSprite(assetPath, tex, new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
        }

        private static Sprite GeneratePlayTriangleSprite(string assetPath)
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            Vector2 a = new Vector2(26f, 74f);
            Vector2 b = new Vector2(26f, 22f);
            Vector2 c = new Vector2(74f, 48f);

            Color goldTop = new Color(1.000f, 0.800f, 0.270f, 1f);
            Color goldBot = new Color(0.961f, 0.651f, 0.137f, 1f);

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                float tVert = Mathf.Clamp01((py - 18f) / 60f);
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    Vector2 p = new Vector2(px, py);
                    Vector2 pLip = new Vector2(px, py + 2.8f);

                    float dShadow = SdfTriangle(pLip, a, b, c) - 9.0f;
                    float dOuter = SdfTriangle(p, a, b, c) - 9.0f;
                    float dInner = SdfTriangle(p, a, b, c) - 3.5f;

                    float alpha = Mathf.Clamp01(0.6f - Mathf.Min(dOuter, dShadow));
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float faceMask = Mathf.Clamp01(0.6f - dOuter);
                    Color baseBorder = Color.Lerp(LipDarkBrown, BorderBrown, faceMask);
                    Color fill = Color.Lerp(goldBot, goldTop, tVert);
                    float innerMask = Mathf.Clamp01(0.5f - dInner);

                    Color col = Color.Lerp(baseBorder, fill, innerMask);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return SaveAndImportGeneratedSprite(assetPath, tex, Vector4.zero);
        }

        private static Sprite GenerateHangingHoleSprite(string assetPath)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(32f, 32f);
            Color deepTealHole = new Color(0.02f, 0.30f, 0.35f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dOuter = Vector2.Distance(p, center) - 24f;
                    float alpha = Mathf.Clamp01(0.6f - dOuter);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float dHole = Vector2.Distance(p, new Vector2(32f, 30.5f)) - 17.5f;
                    float holeBlend = Mathf.Clamp01(0.5f - dHole);
                    Color col = Color.Lerp(BorderBrown, deepTealHole, holeBlend);
                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return SaveAndImportGeneratedSprite(assetPath, tex, Vector4.zero);
        }

        private static Sprite SaveAndImportGeneratedSprite(string assetPath, Texture2D tex, Vector4 sliceBorder)
        {
            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            string dir = Path.GetDirectoryName(diskPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(diskPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!Mathf.Approximately(ti.spritePixelsPerUnit, 100f)) { ti.spritePixelsPerUnit = 100f; dirty = true; }
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (ti.spriteBorder != sliceBorder) { ti.spriteBorder = sliceBorder; dirty = true; }
                if (dirty)
                {
                    ti.SaveAndReimport();
                }
            }

            return LoadLargestSpriteAtPath(assetPath);
        }

        private static float SdfRoundedBox(float px, float py, float cx, float cy, float hx, float hy, float r)
        {
            float dx = Mathf.Abs(px - cx) - (hx - r);
            float dy = Mathf.Abs(py - cy) - (hy - r);
            float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist - r;
        }

        private static float SdfTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static GameObject CreateVerticalScrollList(string name, Transform parent, Sprite whiteSprite, out RectTransform contentRt)
        {
            var root = CreateUiObject(name, parent);
            var scroll = root.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.scrollSensitivity = 36f;

            var viewport = CreateUiPanel("Viewport", root.transform, new Color(1f, 1f, 1f, 0.003f), whiteSprite);
            var viewportRt = viewport.GetComponent<RectTransform>();
            StretchFull(viewportRt);
            viewport.AddComponent<RectMask2D>();

            var content = CreateUiObject("Content", viewport.transform);
            contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 12);
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRt;
            scroll.content = contentRt;
            return root;
        }

        private static void AddRightPlayTriangle(Transform cardParent, Sprite triangleSprite)
        {
            var arrow = CreateUiPanel("PlayArrow", cardParent, Color.white, triangleSprite).GetComponent<Image>();
            arrow.preserveAspect = true;
            arrow.raycastTarget = false;
            SetAnchoredRect(arrow.rectTransform, new Vector2(0.865f, 0.20f), new Vector2(0.958f, 0.80f));
        }

        private static void AddBoardHangingHole(Transform boardParent, Sprite holeSprite)
        {
            var hole = CreateUiPanel("HangingHole", boardParent, Color.white, holeSprite).GetComponent<Image>();
            hole.preserveAspect = true;
            hole.raycastTarget = false;
            SetAnchoredRect(hole.rectTransform, new Vector2(0.468f, 0.958f), new Vector2(0.532f, 0.990f));
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string text,
            int fontSize,
            Color color,
            TextAnchor align,
            int minFontSize = 26,
            bool singleLine = false)
        {
            var go = CreateUiObject(name, parent);
            var txt = go.AddComponent<Text>();
            txt.font = ResolveUiFont();
            txt.fontStyle = FontStyle.Bold;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.lineSpacing = singleLine ? 1.05f : 1.18f;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Min(minFontSize, fontSize);
            txt.resizeTextMaxSize = fontSize;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;

            float lum = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            if (lum > 0.62f)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.16f, 0.06f, 0.03f, 0.92f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            else
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(1f, 0.99f, 0.94f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -1f);
            }

            return txt;
        }

        private static void ConfigureTextScale(Text txt, int maxFontSize, int minFontSize, bool singleLine)
        {
            if (txt == null)
            {
                return;
            }

            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = maxFontSize;
            txt.resizeTextMaxSize = maxFontSize;
            txt.resizeTextMinSize = Mathf.Min(minFontSize, maxFontSize);
            txt.lineSpacing = singleLine ? 1.05f : 1.18f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            Sprite sprite,
            out Text labelText)
        {
            var go = CreateUiPanel(name, parent, bgColor, sprite);
            var btn = go.AddComponent<Button>();
            labelText = CreateText("Label", go.transform, label, 38, textColor, TextAnchor.MiddleCenter, minFontSize: 28, singleLine: false);
            StretchWithPadding(labelText.rectTransform, 22f, 10f);
            return btn;
        }

        private static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static void StretchWithPadding(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void StretchWithPadding(RectTransform rt, float padX, float padY, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetAnchoredRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AssignArray<T>(SerializedProperty prop, T[] items) where T : UnityEngine.Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }

    /// <summary>
    /// Automatically opens SampleScene.unity when Unity Editor boots into an empty Untitled scene
    /// (for example after batchmode PlayMode Test Runner resets Library/LastSceneManagerSetup.txt).
    /// </summary>
    [InitializeOnLoad]
    internal static class OttershiDefaultSceneLoader
    {
        static OttershiDefaultSceneLoader()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += EnsureSampleSceneOpenIfBlank;
        }

        private static void EnsureSampleSceneOpenIfBlank()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) &&
                !active.isDirty &&
                active.rootCount <= 2 &&
                File.Exists("Assets/Scenes/SampleScene.unity"))
            {
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            }
        }
    }
}
#endif
