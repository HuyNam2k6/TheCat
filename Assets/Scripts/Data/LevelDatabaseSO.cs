using System;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "Ottershi/Data/Level Database")]
    public class LevelDatabaseSO : ScriptableObject
    {
        public const int TotalLevels = LevelPresetGenerator.TotalLevels;

        [SerializeField] private LevelConfigSO[] levels = Array.Empty<LevelConfigSO>();

        public int Count
        {
            get
            {
                EnsurePopulated();
                return levels.Length;
            }
        }

        public LevelConfigSO[] Levels
        {
            get
            {
                EnsurePopulated();
                return levels;
            }
        }

        public static LevelDatabaseSO CreateRuntimeFallback()
        {
            var db = CreateInstance<LevelDatabaseSO>();
            db.levels = LevelPresetGenerator.GenerateAll();
            return db;
        }

        public LevelConfigSO GetLevel(int levelNumber)
        {
            EnsurePopulated();
            int index = Mathf.Clamp(levelNumber - 1, 0, levels.Length - 1);
            return levels[index];
        }

        public void SetLevels(LevelConfigSO[] levelConfigs)
        {
            levels = levelConfigs ?? Array.Empty<LevelConfigSO>();
        }

        private void EnsurePopulated()
        {
            if (levels == null || levels.Length < TotalLevels)
            {
                levels = LevelPresetGenerator.GenerateAll();
            }
        }
    }
}
