using System;
using He.Core.SaveLoad;
using UnityEngine;

namespace He.Core.Samples
{
    [Serializable]
    public struct QuickStartProfileData
    {
        public int highScore;
        public int coins;
    }

    /// <summary>
    /// Example <see cref="ISaveable"/> participant wired to <see cref="SaveLoadManager"/>.
    /// </summary>
    public sealed class QuickStartSaveProfile : ISaveable
    {
        public string SaveKey => "quickstart.profile";
        public int HighScore { get; set; }
        public int Coins { get; set; }

        public string CaptureStateJson()
        {
            return JsonUtility.ToJson(new QuickStartProfileData
            {
                highScore = HighScore,
                coins = Coins
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            if (string.IsNullOrEmpty(stateJson))
            {
                return;
            }

            QuickStartProfileData data = JsonUtility.FromJson<QuickStartProfileData>(stateJson);
            HighScore = data.highScore;
            Coins = data.coins;
        }
    }
}
