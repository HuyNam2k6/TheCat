using System;
using System.IO;
using He.Core.SaveLoad;
using NUnit.Framework;
using UnityEngine;

namespace He.Core.Tests
{
    public class SaveLoadTests
    {
        private string m_TempDir;

        [Serializable]
        private struct PlayerState
        {
            public int hp;
            public int gold;
        }

        private sealed class FakeSaveable : ISaveable
        {
            public string SaveKey => "player.stats";
            public int Hp { get; set; }
            public int Gold { get; set; }

            public string CaptureStateJson() => JsonUtility.ToJson(new PlayerState { hp = Hp, gold = Gold });

            public void RestoreStateJson(string stateJson)
            {
                PlayerState state = JsonUtility.FromJson<PlayerState>(stateJson);
                Hp = state.hp;
                Gold = state.gold;
            }
        }

        [SetUp]
        public void SetUp()
        {
            m_TempDir = Path.Combine(Path.GetTempPath(), "HeCoreTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_TempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(m_TempDir))
            {
                Directory.Delete(m_TempDir, true);
            }
        }

        [Test]
        public void SaveLoadManager_RoundTripsSaveablesThroughFileDataService()
        {
            var dataService = new FileDataService(baseDirectory: m_TempDir, subFolder: "Slots");
            var manager = new SaveLoadManager(dataService);
            var player = new FakeSaveable { Hp = 95, Gold = 1234 };
            manager.Register(player);

            manager.SaveSlot("slot_1");
            Assert.That(manager.SlotExists("slot_1"), Is.True);
            Assert.That(manager.ListSlots(), Contains.Item("slot_1"));

            player.Hp = 1;
            player.Gold = 0;

            bool loaded = manager.LoadSlot("slot_1");
            Assert.That(loaded, Is.True);
            Assert.That(player.Hp, Is.EqualTo(95));
            Assert.That(player.Gold, Is.EqualTo(1234));
        }

        [Test]
        public void FileDataService_WithObfuscationKey_RoundTripsAndHidesPlaintext()
        {
            var dataService = new FileDataService(
                baseDirectory: m_TempDir,
                subFolder: "Obfuscated",
                obfuscationKey: "SuperSecretKey!42");

            dataService.Save("hero", new PlayerState { hp = 777, gold = 9999 });

            string rawPath = Path.Combine(m_TempDir, "Obfuscated", "hero.json");
            string fileText = File.ReadAllText(rawPath);
            Assert.That(fileText.Contains("9999"), Is.False);

            PlayerState loaded = dataService.Load<PlayerState>("hero");
            Assert.That(loaded.hp, Is.EqualTo(777));
            Assert.That(loaded.gold, Is.EqualTo(9999));
        }

        [Test]
        public void FileDataService_SanitizesPathTraversalSlotNames()
        {
            var dataService = new FileDataService(baseDirectory: m_TempDir, subFolder: "SafeDir");
            dataService.Save("../escape_attempt", new PlayerState { hp = 10, gold = 20 });

            string outsidePath = Path.Combine(m_TempDir, "escape_attempt.json");
            string insidePath = Path.Combine(m_TempDir, "SafeDir", "escape_attempt.json");

            Assert.That(File.Exists(outsidePath), Is.False);
            Assert.That(File.Exists(insidePath), Is.True);
        }

        [Test]
        public void LoadSlot_WhenSlotMissing_ReturnsFalse()
        {
            var dataService = new FileDataService(baseDirectory: m_TempDir, subFolder: "Empty");
            var manager = new SaveLoadManager(dataService);
            Assert.That(manager.LoadSlot("non_existent"), Is.False);
        }
    }
}
