using System;
using System.Collections.Generic;
using System.IO;
using He.Core.Events;
using He.Core.SaveLoad;
using NUnit.Framework;
using Ottershi.Core;
using Ottershi.Data;
using Ottershi.Gameplay.Conveyor;
using Ottershi.Gameplay.Meta;
using Ottershi.Gameplay.Orders;
using Ottershi.Gameplay.Plates;
using UnityEngine;

namespace Ottershi.Tests.EditMode
{
    [TestFixture]
    public sealed class OttershiGameplayLogicTests
    {
        private readonly List<GameObject> m_TempObjects = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < m_TempObjects.Count; i++)
            {
                if (m_TempObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(m_TempObjects[i]);
                }
            }

            m_TempObjects.Clear();
            EventBusRegistry.ClearAllBuses();
        }

        [Test]
        public void MergeAndOrder_TwoSameUpgradesTo2Star_ThreeTo3Star_DifferentRejected()
        {
            var table = new MergeSlotModel(3);

            Assert.IsTrue(table.TryAddPlate(0, DishType.SalmonNigiri, StarTier.OneStar));
            Assert.AreEqual(StarTier.OneStar, table.GetSlot(0).StarTier);

            // Different dish type must be rejected and leave slot 0 intact
            Assert.IsFalse(table.TryAddPlate(0, DishType.TunaNigiri, StarTier.OneStar));
            Assert.AreEqual(DishType.SalmonNigiri, table.GetSlot(0).Dish);
            Assert.AreEqual(StarTier.OneStar, table.GetSlot(0).StarTier);

            // 2nd same -> 2★, 3rd same -> 3★
            Assert.IsTrue(table.TryAddPlate(0, DishType.SalmonNigiri, StarTier.OneStar));
            Assert.AreEqual(StarTier.TwoStar, table.GetSlot(0).StarTier);

            Assert.IsTrue(table.TryAddPlate(0, DishType.SalmonNigiri, StarTier.OneStar));
            Assert.AreEqual(StarTier.ThreeStar, table.GetSlot(0).StarTier);
            Assert.IsFalse(table.TryAddPlate(0, DishType.SalmonNigiri, StarTier.OneStar), "Already 3★ slot must reject 4th plate");

            // Single order (Lv5: 1 item SalmonNigiri 1★)
            var board = new OrderBoardModel(seed: 101);
            board.ConfigureLevel(5, 5);
            Assert.AreEqual(1, board.ActiveItems.Count);
            var singleRes = board.TrySubmitDish(DishType.SalmonNigiri, StarTier.OneStar, false, false, 0);
            Assert.IsTrue(singleRes.Accepted && singleRes.OrderCompleted);
            Assert.IsFalse(singleRes.CompletedEvent.IsDoubleOrMultiOrder);

            // Double order (Lv9: 2 items)
            board.ConfigureLevel(9, 8);
            Assert.AreEqual(2, board.ActiveItems.Count);
            OrderItemSpec d0 = board.ActiveItems[0];
            OrderItemSpec d1 = board.ActiveItems[1];
            Assert.IsFalse(board.TrySubmitDish(d0.dish, d0.starTier, false, false, 0).OrderCompleted);
            var doubleRes = board.TrySubmitDish(d1.dish, d1.starTier, false, false, 1);
            Assert.IsTrue(doubleRes.Accepted && doubleRes.OrderCompleted);
            Assert.IsTrue(doubleRes.CompletedEvent.IsDoubleOrMultiOrder);

            // Lv30 Final Order with GoldenSushi 3★
            board.ConfigureLevel(30, 12);
            board.GenerateFinalOrderLv30();

            Assert.AreEqual(3, board.ActiveItems.Count);
            Assert.IsTrue(board.NeedsDish(DishType.SalmonNigiri, StarTier.OneStar));
            Assert.IsTrue(board.NeedsDish(DishType.TunaNigiri, StarTier.TwoStar));
            Assert.IsTrue(board.NeedsDish(DishType.GoldenSushi, StarTier.ThreeStar));

            var s1 = board.TrySubmitDish(DishType.SalmonNigiri, StarTier.OneStar, false, false, 0);
            Assert.IsTrue(s1.Accepted);
            Assert.IsFalse(s1.OrderCompleted);

            var s2 = board.TrySubmitDish(DishType.TunaNigiri, StarTier.TwoStar, true, false, 1);
            Assert.IsTrue(s2.Accepted);
            Assert.IsFalse(s2.OrderCompleted);

            var s3 = board.TrySubmitDish(DishType.GoldenSushi, StarTier.ThreeStar, true, true, 2);
            Assert.IsTrue(s3.Accepted);
            Assert.IsTrue(s3.OrderCompleted);
            Assert.IsTrue(s3.CompletedEvent.IncludedGoldenSushi);
            Assert.IsTrue(s3.CompletedEvent.UsedMergedDish);
            Assert.IsTrue(s3.CompletedEvent.UsedCrossoverDish);
            Assert.AreEqual(StarTier.ThreeStar, s3.CompletedEvent.HighestStar);
            Assert.Greater(s3.CompletedEvent.GoldReward, 0);
            Assert.Greater(s3.CompletedEvent.CrabCoinsReward, 0);
        }

        [Test]
        public void Defects_SwipeMiss_Bomb8s_And_FourBoosters()
        {
            // 5 defect groups A..E x C1..C3
            var defectCatalog = DefectCatalogSO.CreateRuntimeFallback();
            Assert.AreEqual(15, defectCatalog.Defects.Count);
            foreach (DefectCategory cat in new[] { DefectCategory.A, DefectCategory.B, DefectCategory.C, DefectCategory.D, DefectCategory.E })
            {
                foreach (DefectClass cls in new[] { DefectClass.C1, DefectClass.C2, DefectClass.C3 })
                {
                    Assert.IsTrue(defectCatalog.TryGetDefect(cat, cls, out DefectSO d), $"Missing defect {cat}/{cls}");
                    Assert.NotNull(d);
                }
            }

            Assert.IsTrue(defectCatalog.TryGetDefect(DefectCategory.D, DefectClass.C1, out DefectSO hazardD));
            Assert.AreEqual(18, hazardD.MinLevel);
            Assert.IsTrue(defectCatalog.TryGetDefect(DefectCategory.E, DefectClass.C3, out DefectSO bombE));
            Assert.AreEqual(19, bombE.MinLevel);
            Assert.AreEqual(8f, bombE.BombFuseSeconds, 0.01f);

            // Swipe Miss deducts exactly 50 Hygiene
            var scoreModel = new ScoreHygieneModel(500);
            scoreModel.ResetForLevel(2, 0, 700, 90f, 500);
            scoreModel.RecordPlateEvaluated(new PlateEvaluatedEvent(
                PlateOutcome.ServedCorrect, DishType.SalmonNigiri, StarTier.OneStar,
                DefectCategory.None, DefectClass.None, 100, 0, 0, true, false));
            Assert.AreEqual(1, scoreModel.CurrentCombo);

            ScoreHygieneDeltaResult missRes = scoreModel.RecordSwipeMiss();
            Assert.AreEqual(-50, missRes.HygieneEvent.Delta);
            Assert.AreEqual(450, scoreModel.CurrentHygiene);
            Assert.AreEqual(0, scoreModel.CurrentCombo, "Swipe Miss should break combo");

            // Bomb 8s explosion penalty & breaks combo
            var plateGo = new GameObject("TestPlate");
            m_TempObjects.Add(plateGo);
            var plate = plateGo.AddComponent<PlateController>();

            int bombEvents = 0;
            var bombBinding = new EventBinding<BombExplodedEvent>(_ => bombEvents++);
            EventBus<BombExplodedEvent>.Register(bombBinding);

            plate.Configure(DishType.TunaNigiri, StarTier.OneStar, DefectCategory.E, DefectClass.C2, true, false, 0, 0.2f);
            Assert.AreEqual(8f, plate.BombRemainingSeconds, 0.01f);
            plate.TickBomb(4f);
            Assert.AreEqual(4f, plate.BombRemainingSeconds, 0.01f);
            Assert.AreEqual(0, bombEvents);

            plate.TickBomb(4.1f);
            Assert.AreEqual(1, bombEvents);

            EventBus<BombExplodedEvent>.Deregister(bombBinding);

            // Bomb explosion penalty on ScoreHygieneModel
            scoreModel.RecordPlateEvaluated(new PlateEvaluatedEvent(
                PlateOutcome.ServedCorrect, DishType.SalmonNigiri, StarTier.OneStar,
                DefectCategory.None, DefectClass.None, 250, 0, 0, true, false));
            Assert.AreEqual(1, scoreModel.CurrentCombo);
            int goldBeforeBomb = scoreModel.CurrentGold;
            scoreModel.RecordBombExploded(0);
            Assert.AreEqual(0, scoreModel.CurrentCombo);
            Assert.Less(scoreModel.CurrentGold, goldBeforeBomb);
            Assert.AreEqual(410, scoreModel.CurrentHygiene); // 450 + 10 (ServedCorrect) - 50 (BombExploded)

            // Conveyor boosters: Magnifier 5s (#752317), ReverseBelt 3s, Freeze 5s, OtterChef clear 100% defects/bombs keeping good plates
            var managerGo = new GameObject("TestConveyorManager");
            m_TempObjects.Add(managerGo);

            var conveyor = managerGo.AddComponent<ConveyorManager>();
            var levelDb = LevelDatabaseSO.CreateRuntimeFallback();
            LevelRuntimeConfig cfg19 = levelDb.GetLevel(19).ToRuntimeConfig();
            conveyor.ConfigureLevel(in cfg19);
            var spawner = conveyor.Spawner;

            PlateController goodPlate = spawner.SpawnPlate(0, DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.3f);
            PlateController defectPlate = spawner.SpawnPlate(0, DishType.TunaNigiri, StarTier.OneStar, DefectCategory.A, DefectClass.C2, false, false, 0.4f);
            PlateController bombPlate = spawner.SpawnPlate(0, DishType.EbiNigiri, StarTier.OneStar, DefectCategory.E, DefectClass.C1, true, false, 0.5f);

            // Magnifier 5s
            conveyor.ActivateBooster(BoosterType.Magnifier);
            Assert.IsTrue(conveyor.IsMagnifierActive);
            Assert.IsFalse(goodPlate.IsMagnifierHighlighted);
            Assert.IsTrue(defectPlate.IsMagnifierHighlighted);
            Assert.IsTrue(bombPlate.IsMagnifierHighlighted);
            conveyor.StepSimulation(4.9f);
            Assert.IsTrue(conveyor.IsMagnifierActive);
            conveyor.StepSimulation(0.2f);
            Assert.IsFalse(conveyor.IsMagnifierActive);

            // ReverseBelt 3s (re-center plates at 0.5f so Magnifier's 5.1s transit doesn't despawn them)
            conveyor.ClearAllPlates();
            goodPlate = spawner.SpawnPlate(0, DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.5f);
            defectPlate = spawner.SpawnPlate(0, DishType.TunaNigiri, StarTier.OneStar, DefectCategory.A, DefectClass.C2, false, false, 0.6f);
            bombPlate = spawner.SpawnPlate(0, DishType.EbiNigiri, StarTier.OneStar, DefectCategory.E, DefectClass.C1, true, false, 0.7f);

            float progressBeforeReverse = goodPlate.NormalizedProgress;
            conveyor.ActivateBooster(BoosterType.ReverseBelt);
            Assert.IsTrue(conveyor.IsReversed);
            conveyor.StepSimulation(1.0f);
            Assert.Less(goodPlate.NormalizedProgress, progressBeforeReverse);
            conveyor.StepSimulation(2.1f);
            Assert.IsFalse(conveyor.IsReversed);

            // Freeze 5s
            float progressBeforeFreeze = goodPlate.NormalizedProgress;
            float bombBeforeFreeze = bombPlate.BombRemainingSeconds;
            conveyor.ActivateBooster(BoosterType.Freeze);
            Assert.IsTrue(conveyor.IsFrozen);
            conveyor.StepSimulation(4.5f);
            Assert.AreEqual(progressBeforeFreeze, goodPlate.NormalizedProgress, 0.0001f);
            Assert.AreEqual(bombBeforeFreeze, bombPlate.BombRemainingSeconds, 0.0001f);
            conveyor.StepSimulation(0.6f);
            Assert.IsFalse(conveyor.IsFrozen);

            // OtterChef clears 100% defects & bombs while keeping good plates
            int expectedDefects = 0;
            int expectedGood = 0;
            for (int i = 0; i < spawner.ActivePlates.Count; i++)
            {
                if (spawner.ActivePlates[i].IsDefectOrHazard) expectedDefects++;
                else expectedGood++;
            }

            int cleared = conveyor.ApplyOtterChefClear();
            Assert.AreEqual(expectedDefects, cleared);
            Assert.AreEqual(expectedGood, spawner.ActiveCount);
            Assert.IsTrue(goodPlate.gameObject.activeSelf);
            Assert.IsFalse(defectPlate.gameObject.activeSelf);
            Assert.IsFalse(bombPlate.gameObject.activeSelf);
            for (int i = 0; i < spawner.ActivePlates.Count; i++)
            {
                Assert.IsFalse(spawner.ActivePlates[i].IsDefectOrHazard);
            }
        }

        [Test]
        public void ComboMilestones_AccuracyGates_And_All30Levels()
        {
            var score = new ScoreHygieneModel(500);
            score.ResetForLevel(26, 10, 8300, 96f, 500);

            int hit5 = 0, hit10 = 0, hit20 = 0, hit30 = 0;
            bool enteredFrenzy = false;

            for (int i = 0; i < 30; i++)
            {
                ScoreHygieneDeltaResult r = score.RecordPlateEvaluated(new PlateEvaluatedEvent(
                    PlateOutcome.ServedCorrect, DishType.SalmonNigiri, StarTier.OneStar,
                    DefectCategory.None, DefectClass.None, 100, 0, 0, true, false));
                if (r.ComboEvent.MilestoneReached == 5) hit5++;
                if (r.ComboEvent.MilestoneReached == 10) hit10++;
                if (r.ComboEvent.MilestoneReached == 20) hit20++;
                if (r.ComboEvent.MilestoneReached == 30) hit30++;
                enteredFrenzy |= r.ComboEvent.IsFrenzyActive;
            }

            Assert.AreEqual(1, hit5);
            Assert.AreEqual(1, hit10);
            Assert.AreEqual(1, hit20);
            Assert.AreEqual(1, hit30);
            Assert.IsTrue(enteredFrenzy);
            Assert.AreEqual(1.30f, score.ComboBonusMultiplier, 0.001f);

            // Accuracy gate Lv30 >= 98%
            score.ResetForLevel(30, 12, 12000, 98f, 500);
            for (int i = 0; i < 97; i++)
            {
                score.RecordPlateEvaluated(new PlateEvaluatedEvent(
                    PlateOutcome.ServedCorrect, DishType.SalmonNigiri, StarTier.OneStar,
                    DefectCategory.None, DefectClass.None, 100, 0, 0, true, false));
            }
            for (int i = 0; i < 3; i++)
            {
                score.RecordPlateEvaluated(new PlateEvaluatedEvent(
                    PlateOutcome.ServedWrongOrder, DishType.TunaNigiri, StarTier.OneStar,
                    DefectCategory.None, DefectClass.None, 0, 0, 0, false, true));
            }
            for (int i = 0; i < 12; i++)
            {
                score.RecordOrderCompleted(new OrderCompletedEvent(
                    i, 3, StarTier.ThreeStar, 500, 20, true, true, true, i == 11, 0b111));
            }

            LevelEndedEvent failLv30 = score.BuildLevelEndedResult();
            Assert.AreEqual(97f, failLv30.AccuracyPercent, 0.01f);
            Assert.IsFalse(failLv30.Passed, "97% accuracy must fail Lv30 >= 98% gate");

            // 30 levels deterministic database check
            var db = LevelDatabaseSO.CreateRuntimeFallback();
            Assert.AreEqual(30, db.Count);
            for (int lv = 1; lv <= 30; lv++)
            {
                LevelConfigSO cfg = db.GetLevel(lv);
                Assert.NotNull(cfg);
                Assert.AreEqual(lv, cfg.LevelNumber);
                Assert.GreaterOrEqual(cfg.RequiredAccuracyPercent, 90f);
                Assert.LessOrEqual(cfg.RequiredAccuracyPercent, 98f);
                Assert.IsFalse(string.IsNullOrEmpty(cfg.Star1QuestDescription));
                Assert.IsFalse(string.IsNullOrEmpty(cfg.Star2QuestDescription));
                Assert.IsFalse(string.IsNullOrEmpty(cfg.Star3QuestDescription));
            }
        }

        [Test]
        public void ShopDynamicPricing_And_SaveLoadRoundTrip()
        {
            var shop = new BoosterShopModel(initialCrabCoins: 5000, 1, 1, 1, 1);
            DateTime day = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);

            // First 3 purchases of the day at base price (120)
            for (int i = 0; i < 3; i++)
            {
                Assert.IsFalse(shop.IsDynamicPricingActive(day));
                Assert.AreEqual(120, shop.GetCurrentBoosterPrice(BoosterType.Magnifier, day));
                Assert.IsTrue(shop.TryBuyBooster(BoosterType.Magnifier, day));
            }

            // 4th purchase+ increases by +10% (120 -> 132)
            Assert.IsTrue(shop.IsDynamicPricingActive(day));
            Assert.AreEqual(132, shop.GetCurrentBoosterPrice(BoosterType.Magnifier, day));
            Assert.IsTrue(shop.TryBuyBooster(BoosterType.Magnifier, day));
            Assert.AreEqual(5, shop.GetStock(BoosterType.Magnifier));

            // Unlock & equip skin
            Assert.IsTrue(shop.TryUnlockSkin(OttySkinId.Banana));
            Assert.IsTrue(shop.TryEquipSkin(OttySkinId.Banana));

            // Save & Load via SaveLoadManager + FileDataService in isolated temp folder
            string tempDir = Path.Combine(Path.GetTempPath(), "OttershiTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var dataService = new FileDataService(baseDirectory: tempDir, subFolder: "Saves");
                var saveA = new OttershiSaveData(dataService);
                saveA.RecordLevelResult(new LevelEndedEvent(1, true, 3, 1850, 96.5f, 480, 75));
                saveA.SyncFromShop(shop);
                saveA.Save("test_slot");

                var saveB = new OttershiSaveData(dataService);
                Assert.IsTrue(saveB.Load("test_slot"));
                Assert.AreEqual(2, saveB.HighestUnlockedLevel);
                Assert.AreEqual(3, saveB.Stars[0]);
                Assert.AreEqual(1850, saveB.BestScore[0]);
                Assert.AreEqual(96.5f, saveB.BestAccuracy[0], 0.01f);
                Assert.AreEqual(shop.CrabCoins, saveB.TotalCrabCoins);
                Assert.AreEqual(5, saveB.BoosterStocks[(int)BoosterType.Magnifier]);
                Assert.AreEqual(4, saveB.DailyPurchaseCount);
                Assert.AreEqual(OttySkinId.Banana, saveB.SelectedSkin);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Test]
        public void ThreeBosses_Mei_Ryu_And_VulpesThreePhases()
        {
            var commands = new List<BossTickCommand>(8);
            var boss = new BossEncounterModel(seed: 7);

            // Lv17 Mei: trap + 1.2s/4s surge
            boss.Configure(BossId.Mei, 2, 0);
            boss.Tick(3f, commands);
            Assert.IsTrue(commands.Exists(c => c.SpawnTrap));
            Assert.IsTrue(commands.Exists(c => c.TriggerSurge && Math.Abs(c.SurgeSpeedSeconds - 1.2f) < 0.01f && Math.Abs(c.SurgeDurationSeconds - 4f) < 0.01f));

            // Lv25 Ryu: random single lane 0.9s/4s surge
            boss.Configure(BossId.Ryu, 3, 10);
            boss.Tick(3f, commands);
            Assert.IsTrue(commands.Exists(c => c.TriggerSurge && c.SurgeLane >= 0 && c.SurgeLane < 3 && Math.Abs(c.SurgeSpeedSeconds - 0.9f) < 0.01f && Math.Abs(c.SurgeDurationSeconds - 4f) < 0.01f));

            // Lv30 Vulpes: 3 phases (Speed -> 7s Reversal -> Final Chaos)
            boss.Configure(BossId.Vulpes, 3, 12);
            Assert.AreEqual(1, boss.CurrentPhase);
            boss.Tick(3f, commands);
            Assert.IsTrue(commands.Exists(c => c.Event.ActionType == BossActionType.VulpesSpeedBurst));

            // Phase 2
            boss.SetOrderProgress(4, commands);
            Assert.AreEqual(2, boss.CurrentPhase);
            boss.Tick(7.5f, commands);
            Assert.IsTrue(commands.Exists(c => c.TriggerReversal && c.Event.ActionType == BossActionType.VulpesLaneReversal));

            // Phase 3
            boss.SetOrderProgress(8, commands);
            Assert.AreEqual(3, boss.CurrentPhase);
            boss.Tick(7.5f, commands);
            Assert.IsTrue(commands.Exists(c => c.SpawnTrap && c.TriggerSurge));
            Assert.IsTrue(commands.Exists(c => c.TriggerReversal));
        }

        [Test]
        public void KeepOnlyLevels1To4_And_MergeDiscardAntiSoftLock()
        {
            var managerGo = new GameObject("KeepConveyor");
            m_TempObjects.Add(managerGo);
            var conveyor = managerGo.AddComponent<ConveyorManager>();
            var db = LevelDatabaseSO.CreateRuntimeFallback();
            LevelRuntimeConfig cfg1 = db.GetLevel(1).ToRuntimeConfig();
            conveyor.ConfigureLevel(in cfg1);

            var score = new ScoreHygieneModel(500);
            score.ResetForLevel(3, 0, 1000, 90f, 500);

            var binding = new EventBinding<PlateEvaluatedEvent>(e => score.RecordPlateEvaluated(in e));
            EventBus<PlateEvaluatedEvent>.Register(binding);
            try
            {
                PlateController clean = conveyor.Spawner.SpawnPlate(
                    0, DishType.SalmonNigiri, StarTier.OneStar,
                    DefectCategory.None, DefectClass.None, false, false, 0.95f);
                conveyor.StepSimulation(2.0f);

                Assert.GreaterOrEqual(score.CurrentGold, 100, "Level 1-4 KEEP must award Gold when clean plate reaches end of belt");
                Assert.AreEqual(1, score.GoodPlatesServed, "Level 1-4 KEEP must increment GoodPlatesServed for Level 3 Star 2");

                // Merge slot discard prevents 3-slot soft-lock
                var mergeGo = new GameObject("MergeDiscardTest");
                m_TempObjects.Add(mergeGo);
                var mergeCtrl = mergeGo.AddComponent<OrderTableMergeController>();
                Assert.IsTrue(mergeCtrl.Model.TryAddPlate(0, DishType.TamagoNigiri));
                Assert.IsTrue(mergeCtrl.GetSlot(0).IsOccupied);
                Assert.IsTrue(mergeCtrl.DiscardSlotToTrash(0));
                Assert.IsFalse(mergeCtrl.GetSlot(0).IsOccupied);
            }
            finally
            {
                EventBus<PlateEvaluatedEvent>.Deregister(binding);
            }
        }

        [Test]
        public void AuditedEdgeCases_MeiTrap_Lv17GoldTarget_MultiLaneMerge_FreezeRejectSnap_Lv22Speeds_And_SkinSOPrices()
        {
            var db = LevelDatabaseSO.CreateRuntimeFallback();

            // 1. Lv17 Mei requires 4,500 Gold (TargetOrders == 0) and Mei traps are NOT 8s Bombs
            LevelConfigSO lv17 = db.GetLevel(17);
            Assert.AreEqual(0, lv17.TargetOrders, "Lv17 Mei must use 4,500 Gold target, not premature order count");
            Assert.AreEqual(4500, lv17.TargetGold);

            var conveyorGo = new GameObject("AuditConveyor");
            m_TempObjects.Add(conveyorGo);
            var conveyor = conveyorGo.AddComponent<ConveyorManager>();
            LevelRuntimeConfig cfg17 = lv17.ToRuntimeConfig();
            conveyor.ConfigureLevel(in cfg17);

            var bossGo = new GameObject("AuditBoss");
            m_TempObjects.Add(bossGo);
            var bossCtrl = bossGo.AddComponent<BossEncounterController>();
            EventBus<LevelStartedEvent>.Raise(new LevelStartedEvent(17, BossId.Mei, 2, 0, 4500, 94f));
            bossCtrl.Model.Tick(3f, new List<BossTickCommand>()); // warm model check

            conveyor.SpawnBossTrap(0, DishType.SalmonNigiri, DefectCategory.C, DefectClass.C2, isBomb: false);
            Assert.AreEqual(1, conveyor.ActivePlateCount);
            Assert.IsFalse(conveyor.GetActivePlates()[0].IsBomb, "Mei Lv17 trap plate must not be a ticking Bomb");
            conveyor.ClearAllPlates();

            // 2. Lv22 Three Belts has distinct lane speeds (1.7s, 1.8s, 1.6s)
            LevelRuntimeConfig cfg22 = db.GetLevel(22).ToRuntimeConfig();
            conveyor.ConfigureLevel(in cfg22);
            Assert.AreEqual(1.7f, conveyor.GetEffectiveSecondsPerPlate(0), 0.01f);
            Assert.AreEqual(1.8f, conveyor.GetEffectiveSecondsPerPlate(1), 0.01f);
            Assert.AreEqual(1.6f, conveyor.GetEffectiveSecondsPerPlate(2), 0.01f);

            // 3. Rejected plate dropped on Order Table while Frozen snaps back to lane position immediately
            conveyor.ActivateBooster(BoosterType.Freeze, 5f);
            Assert.IsTrue(conveyor.IsFrozen);
            PlateController dragged = conveyor.Spawner.SpawnPlate(0, DishType.UnagiNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, false, false, 0.5f);
            Vector3 expectedBeltPos = conveyor.EvaluateLaneWorldPosition(0, 0.5f);
            dragged.transform.position = new Vector3(0f, -3.8f, 0f); // dragged down over UI

            var mergeGo = new GameObject("AuditMerge");
            m_TempObjects.Add(mergeGo);
            var mergeCtrl = mergeGo.AddComponent<OrderTableMergeController>();
            // Fill all 3 merge slots with other dishes so Unagi is rejected
            mergeCtrl.Model.TryAddPlate(0, DishType.SalmonNigiri);
            mergeCtrl.Model.TryAddPlate(1, DishType.TunaNigiri);
            mergeCtrl.Model.TryAddPlate(2, DishType.EbiNigiri);

            var inputGo = new GameObject("AuditInput");
            m_TempObjects.Add(inputGo);
            var input = inputGo.AddComponent<PlateInputHandler>();
            input.SetTargets(null, null, null, mergeCtrl, null, null);
            Assert.IsFalse(input.HandleDropResult(dragged, overTrashBin: false, overOrderTable: true));
            Assert.AreEqual(expectedBeltPos.x, dragged.transform.position.x, 0.01f);
            Assert.AreEqual(expectedBeltPos.y, dragged.transform.position.y, 0.01f);
            conveyor.ClearAllPlates();

            // 4. Multi-lane 3-star merge preserves all 3 lane bits for Lv22/Lv23 Star 2 quest
            var boardGo = new GameObject("AuditBoard");
            m_TempObjects.Add(boardGo);
            var boardCtrl = boardGo.AddComponent<OrderBoardController>();
            boardCtrl.ConfigureLevel(23, 1);
            boardCtrl.Model.SetCustomOrder(new OrderItemSpec(DishType.SalmonNigiri, StarTier.ThreeStar));

            mergeCtrl.ClearAllSlots();
            var score = new ScoreHygieneModel(500);
            score.ResetForLevel(23, 1, 6800, 96f, 500);

            var orderBinding = new EventBinding<OrderCompletedEvent>(e => score.RecordOrderCompleted(in e));
            var plateBinding = new EventBinding<PlateEvaluatedEvent>(e => score.RecordPlateEvaluated(in e));
            EventBus<OrderCompletedEvent>.Register(orderBinding);
            EventBus<PlateEvaluatedEvent>.Register(plateBinding);
            try
            {
                Assert.IsTrue(mergeCtrl.TryAcceptPlate(DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, laneIndex: 0, false, false));
                Assert.IsTrue(mergeCtrl.TryAcceptPlate(DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, laneIndex: 1, false, false));
                Assert.IsTrue(mergeCtrl.TryAcceptPlate(DishType.SalmonNigiri, StarTier.OneStar, DefectCategory.None, DefectClass.None, laneIndex: 2, false, false));

                Assert.AreEqual(0b111, score.DistinctLanesServedMask, "Merging 3 plates from lanes 0, 1, 2 must record all 3 lanes");
                Assert.AreEqual(3, score.EvaluateStars());
            }
            finally
            {
                EventBus<OrderCompletedEvent>.Deregister(orderBinding);
                EventBus<PlateEvaluatedEvent>.Deregister(plateBinding);
            }

            // 5. Failed level grants 0 Crab Coins & 0 wallet Gold; OttySkinConfigSO syncs Banana = 400
            var failScore = new ScoreHygieneModel(500);
            failScore.ResetForLevel(5, 5, 1500, 92f, 500);
            failScore.RecordOrderCompleted(new OrderCompletedEvent(0, 1, StarTier.OneStar, 100, 25, false, false, false, false, 1));
            LevelEndedEvent failedEvt = failScore.BuildLevelEndedResult();
            Assert.IsFalse(failedEvt.Passed);
            Assert.AreEqual(0, failedEvt.CrabCoinsEarned, "Failed level must award 0 Crab Coins");

            var skinCfg = OttySkinConfigSO.CreateRuntimeFallback();
            var boosterCfg = BoosterConfigSO.CreateRuntimeFallback();
            var shopModel = new BoosterShopModel(initialCrabCoins: 400);
            shopModel.ApplyConfigs(boosterCfg, skinCfg);
            Assert.AreEqual(400, shopModel.GetSkinPrice(OttySkinId.Banana));
            Assert.IsTrue(shopModel.TryUnlockSkin(OttySkinId.Banana));
            Assert.AreEqual(0, shopModel.CrabCoins);
        }
    }
}
