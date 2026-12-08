using System;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.SaveLoad;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Meta
{
    [Serializable]
    public sealed class OttershiProfilePayload
    {
        public int highestUnlockedLevel = 1;
        public int[] stars = new int[OttershiSaveData.MaxLevels];
        public int[] bestScore = new int[OttershiSaveData.MaxLevels];
        public float[] bestAccuracy = new float[OttershiSaveData.MaxLevels];
        public int totalGold;
        public int totalCrabCoins;
        public int[] boosterStocks = new int[BoosterShopModel.BoosterCount];
        public int dailyPurchaseCount;
        public string lastPurchaseDateUtc = string.Empty;
        public int unlockedSkinMask = 1;
        public OttySkinId selectedSkin = OttySkinId.DefaultChef;
    }

    /// <summary>
    /// Pure C# ISaveable profile data backed by He.Core.SaveLoad.SaveLoadManager + FileDataService.
    /// </summary>
    public sealed class OttershiSaveData : ISaveable
    {
        public const string ProfileSaveKey = "ottershi_profile";
        public const string DefaultSlotName = "ottershi_save";
        public const int MaxLevels = 30;

        private OttershiProfilePayload m_Payload = new();
        private readonly SaveLoadManager m_SaveLoadManager;

        public string SaveKey => ProfileSaveKey;
        public OttershiProfilePayload Data => m_Payload;
        public SaveLoadManager SaveLoadManager => m_SaveLoadManager;

        public int HighestUnlockedLevel
        {
            get => m_Payload.highestUnlockedLevel;
            set => m_Payload.highestUnlockedLevel = Math.Clamp(value, 1, MaxLevels);
        }

        public int[] Stars => m_Payload.stars;
        public int[] BestScore => m_Payload.bestScore;
        public float[] BestAccuracy => m_Payload.bestAccuracy;

        public int TotalGold
        {
            get => m_Payload.totalGold;
            set => m_Payload.totalGold = Math.Max(0, value);
        }

        public int TotalCrabCoins
        {
            get => m_Payload.totalCrabCoins;
            set => m_Payload.totalCrabCoins = Math.Max(0, value);
        }

        public int[] BoosterStocks => m_Payload.boosterStocks;

        public int DailyPurchaseCount
        {
            get => m_Payload.dailyPurchaseCount;
            set => m_Payload.dailyPurchaseCount = Math.Max(0, value);
        }

        public string LastPurchaseDateUtc
        {
            get => m_Payload.lastPurchaseDateUtc;
            set => m_Payload.lastPurchaseDateUtc = value ?? string.Empty;
        }

        public int UnlockedSkinMask
        {
            get => m_Payload.unlockedSkinMask;
            set => m_Payload.unlockedSkinMask = value | 1;
        }

        public OttySkinId SelectedSkin
        {
            get => m_Payload.selectedSkin;
            set => m_Payload.selectedSkin = value;
        }

        public OttershiSaveData(IDataService dataService = null)
        {
            m_SaveLoadManager = new SaveLoadManager(dataService ?? new FileDataService());
            m_SaveLoadManager.Register(this);
            EnsureArrayLengths();
        }

        public string CaptureStateJson()
        {
            EnsureArrayLengths();
            return JsonUtility.ToJson(m_Payload);
        }

        public void RestoreStateJson(string stateJson)
        {
            if (string.IsNullOrWhiteSpace(stateJson))
            {
                m_Payload = new OttershiProfilePayload();
                EnsureArrayLengths();
                return;
            }

            OttershiProfilePayload loaded = JsonUtility.FromJson<OttershiProfilePayload>(stateJson);
            m_Payload = loaded ?? new OttershiProfilePayload();
            EnsureArrayLengths();
        }

        public void Save(string slotName = DefaultSlotName)
        {
            m_SaveLoadManager.SaveSlot(slotName, overwrite: true);
        }

        public bool Load(string slotName = DefaultSlotName)
        {
            return m_SaveLoadManager.LoadSlot(slotName);
        }

        public void RecordLevelResult(in LevelEndedEvent evt)
        {
            int idx = Math.Clamp(evt.LevelNumber, 1, MaxLevels) - 1;
            if (evt.Passed)
            {
                if (evt.LevelNumber >= m_Payload.highestUnlockedLevel && evt.LevelNumber < MaxLevels)
                {
                    m_Payload.highestUnlockedLevel = evt.LevelNumber + 1;
                }

                if (evt.StarsEarned > m_Payload.stars[idx])
                {
                    m_Payload.stars[idx] = Math.Clamp(evt.StarsEarned, 0, 3);
                }
            }

            if (evt.FinalScore > m_Payload.bestScore[idx])
            {
                m_Payload.bestScore[idx] = evt.FinalScore;
            }

            if (evt.AccuracyPercent > m_Payload.bestAccuracy[idx])
            {
                m_Payload.bestAccuracy[idx] = evt.AccuracyPercent;
            }
        }

        public void SyncFromShop(BoosterShopModel shop)
        {
            if (shop == null)
            {
                return;
            }

            m_Payload.totalGold = shop.Gold;
            m_Payload.totalCrabCoins = shop.CrabCoins;
            shop.CopyStocksTo(m_Payload.boosterStocks);
            m_Payload.dailyPurchaseCount = shop.DailyPurchaseCount;
            m_Payload.lastPurchaseDateUtc = shop.LastPurchaseDateUtc;
            m_Payload.unlockedSkinMask = shop.UnlockedSkinMask;
            m_Payload.selectedSkin = shop.SelectedSkin;
        }

        public void ApplyToShop(BoosterShopModel shop)
        {
            if (shop == null)
            {
                return;
            }

            shop.RestoreState(
                m_Payload.totalGold,
                m_Payload.totalCrabCoins,
                m_Payload.boosterStocks,
                m_Payload.dailyPurchaseCount,
                m_Payload.lastPurchaseDateUtc,
                m_Payload.unlockedSkinMask,
                m_Payload.selectedSkin);
        }

        private void EnsureArrayLengths()
        {
            m_Payload.highestUnlockedLevel = Math.Clamp(m_Payload.highestUnlockedLevel, 1, MaxLevels);
            m_Payload.unlockedSkinMask |= 1;

            if (m_Payload.stars == null || m_Payload.stars.Length != MaxLevels)
            {
                var next = new int[MaxLevels];
                if (m_Payload.stars != null)
                {
                    Array.Copy(m_Payload.stars, next, Math.Min(m_Payload.stars.Length, MaxLevels));
                }
                m_Payload.stars = next;
            }

            if (m_Payload.bestScore == null || m_Payload.bestScore.Length != MaxLevels)
            {
                var next = new int[MaxLevels];
                if (m_Payload.bestScore != null)
                {
                    Array.Copy(m_Payload.bestScore, next, Math.Min(m_Payload.bestScore.Length, MaxLevels));
                }
                m_Payload.bestScore = next;
            }

            if (m_Payload.bestAccuracy == null || m_Payload.bestAccuracy.Length != MaxLevels)
            {
                var next = new float[MaxLevels];
                if (m_Payload.bestAccuracy != null)
                {
                    Array.Copy(m_Payload.bestAccuracy, next, Math.Min(m_Payload.bestAccuracy.Length, MaxLevels));
                }
                m_Payload.bestAccuracy = next;
            }

            if (m_Payload.boosterStocks == null || m_Payload.boosterStocks.Length != BoosterShopModel.BoosterCount)
            {
                var next = new int[BoosterShopModel.BoosterCount];
                if (m_Payload.boosterStocks != null)
                {
                    Array.Copy(m_Payload.boosterStocks, next, Math.Min(m_Payload.boosterStocks.Length, BoosterShopModel.BoosterCount));
                }
                m_Payload.boosterStocks = next;
            }
        }
    }
}
