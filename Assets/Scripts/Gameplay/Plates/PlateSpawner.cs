using System;
using System.Collections.Generic;
using He.Core.Patterns;
using He.Core.Pooling;
using He.Core.Timers;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Gameplay.Plates
{
    public class PlateSpawner : MonoBehaviour
    {
        public const int MaxLanes = 3;
        private const int DefaultPoolPrewarm = 24;
        private const int DefaultPoolMaxSize = 64;
        private const int RegularDishCount = 10; // SalmonNigiri..IkuraGunkan (0..9)

        [SerializeField] private PlateController platePrefab;
        [SerializeField] private Transform plateContainer;
        [SerializeField] private int prewarmCount = DefaultPoolPrewarm;

        private readonly List<PlateController> m_ActivePlates = new(32);
        private readonly FrequencyTimer[] m_LaneTimers = new FrequencyTimer[MaxLanes];
        private readonly bool[] m_LaneForwards = new bool[MaxLanes];
        private Action<PlateController> m_CachedReturnCallback;

        private ComponentPool<PlateController> m_Pool;
        private GameObject m_FallbackTemplate;
        private LevelRuntimeConfig m_Config;
        private IDishCatalog m_Catalog;
        private int m_ActiveLaneCount = 1;
        private bool m_IsMagnifierActive;
        private bool m_Initialized;

        public IReadOnlyList<PlateController> ActivePlates => m_ActivePlates;
        public int ActiveCount => m_ActivePlates.Count;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            ReleaseAllPlates();
            m_Pool?.Dispose();
            m_Pool = null;

            for (int i = 0; i < MaxLanes; i++)
            {
                m_LaneTimers[i]?.Dispose();
                m_LaneTimers[i] = null;
            }

            if (m_FallbackTemplate != null)
            {
                DestroyImmediate(m_FallbackTemplate);
                m_FallbackTemplate = null;
            }
        }

        public void Configure(in LevelRuntimeConfig config, int activeLaneCount)
        {
            EnsureInitialized();

            m_Config = config;
            m_ActiveLaneCount = Mathf.Clamp(activeLaneCount, 1, MaxLanes);
            m_LaneForwards[0] = config.Lane0Forward;
            m_LaneForwards[1] = config.Lane1Forward;
            m_LaneForwards[2] = config.Lane2Forward;

            float baseInterval = Mathf.Max(0.25f, config.BaseSecondsPerPlate);
            for (int i = 0; i < MaxLanes; i++)
            {
                m_LaneTimers[i].SetFrequency(1f / baseInterval);
                m_LaneTimers[i].Reset();
                if (i < m_ActiveLaneCount)
                {
                    m_LaneTimers[i].Start();
                }
                else
                {
                    m_LaneTimers[i].Stop();
                }
            }
        }

        public void SetLaneForward(int laneIndex, bool forward)
        {
            if (laneIndex >= 0 && laneIndex < MaxLanes)
            {
                m_LaneForwards[laneIndex] = forward;
            }
        }

        public void SetLaneSpawnInterval(int laneIndex, float secondsPerPlate)
        {
            EnsureInitialized();
            if (laneIndex < 0 || laneIndex >= MaxLanes)
            {
                return;
            }

            float safeInterval = Mathf.Max(0.25f, secondsPerPlate);
            m_LaneTimers[laneIndex].SetFrequency(1f / safeInterval);
        }

        public void SetMagnifierActive(bool active)
        {
            m_IsMagnifierActive = active;
            for (int i = 0; i < m_ActivePlates.Count; i++)
            {
                PlateController plate = m_ActivePlates[i];
                if (plate != null)
                {
                    plate.SetMagnifierHighlight(active);
                }
            }
        }

        public void StepTimers(float deltaTime, bool isPaused, bool isFrozen, bool isReversing)
        {
            if (isPaused || isFrozen || isReversing || deltaTime <= 0f)
            {
                return;
            }

            EnsureInitialized();
            for (int i = 0; i < m_ActiveLaneCount; i++)
            {
                m_LaneTimers[i].Tick(deltaTime);
            }
        }

        public PlateController SpawnNextForLane(int laneIndex)
        {
            EnsureInitialized();

            int clampedLane = Mathf.Clamp(laneIndex, 0, m_ActiveLaneCount - 1);
            StarTier star = RollStarTier(m_Config, UnityEngine.Random.value);
            DishType dish = RollDish(m_Config, star, UnityEngine.Random.value);

            RollDefect(
                m_Config,
                UnityEngine.Random.value,
                UnityEngine.Random.value,
                UnityEngine.Random.value,
                UnityEngine.Random.value,
                out DefectCategory defectCategory,
                out DefectClass defectClass,
                out bool isBomb);

            float startProgress = m_LaneForwards[clampedLane] ? 0f : 1f;
            return SpawnPlate(clampedLane, dish, star, defectCategory, defectClass, isBomb, false, startProgress);
        }

        public PlateController SpawnBossTrap(
            int laneIndex,
            DishType dish,
            DefectCategory defect,
            DefectClass defectClass,
            bool isBomb)
        {
            EnsureInitialized();

            int clampedLane = Mathf.Clamp(laneIndex, 0, m_ActiveLaneCount - 1);
            DefectCategory resolvedDefect = isBomb && defect == DefectCategory.None
                ? DefectCategory.E
                : (defect == DefectCategory.None ? DefectCategory.C : defect);
            DefectClass resolvedClass = defectClass == DefectClass.None ? DefectClass.C2 : defectClass;
            float startProgress = m_LaneForwards[clampedLane] ? 0f : 1f;

            return SpawnPlate(
                clampedLane,
                dish,
                StarTier.OneStar,
                resolvedDefect,
                resolvedClass,
                isBomb || resolvedDefect == DefectCategory.E,
                isBossSpawned: true,
                initialProgress: startProgress);
        }

        public PlateController SpawnPlate(
            int laneIndex,
            DishType dish,
            StarTier starTier,
            DefectCategory defectCategory,
            DefectClass defectClass,
            bool isBomb,
            bool isBossSpawned,
            float initialProgress = -1f)
        {
            EnsureInitialized();

            int clampedLane = Mathf.Clamp(laneIndex, 0, MaxLanes - 1);
            float progress = initialProgress >= 0f
                ? Mathf.Clamp01(initialProgress)
                : (m_LaneForwards[clampedLane] ? 0f : 1f);

            ResolveCatalogVisuals(dish, defectCategory != DefectCategory.None || isBomb, out Sprite plateSprite, out Sprite dishSprite);

            PlateController plate = m_Pool.Get();
            plate.Configure(
                dish,
                starTier,
                defectCategory,
                defectClass,
                isBomb,
                isBossSpawned,
                clampedLane,
                progress,
                plateSprite,
                dishSprite,
                m_CachedReturnCallback);

            if (m_IsMagnifierActive)
            {
                plate.SetMagnifierHighlight(true);
            }

            m_ActivePlates.Add(plate);
            return plate;
        }

        public bool ReleasePlate(PlateController plate)
        {
            if (plate == null || m_Pool == null)
            {
                return false;
            }

            m_ActivePlates.Remove(plate);
            return m_Pool.Release(plate);
        }

        public void ReleaseAllPlates()
        {
            m_ActivePlates.Clear();
            m_Pool?.ReleaseAllActive();
        }

        public static StarTier RollStarTier(in LevelRuntimeConfig config, float roll01)
        {
            if (config.AllowThreeStar && roll01 >= 0.80f)
            {
                return StarTier.ThreeStar;
            }

            if (config.AllowTwoStar && roll01 >= 0.45f)
            {
                return StarTier.TwoStar;
            }

            return StarTier.OneStar;
        }

        public static DishType RollDish(in LevelRuntimeConfig config, StarTier starTier, float roll01)
        {
            if (config.IsFinalLevel30 && starTier == StarTier.ThreeStar && roll01 >= 0.70f)
            {
                return DishType.GoldenSushi;
            }

            int maxIndex = config.LevelNumber <= 1 ? 4 : RegularDishCount;
            int index = Mathf.Clamp(Mathf.FloorToInt(roll01 * maxIndex), 0, maxIndex - 1);
            return (DishType)index;
        }

        public static void RollDefect(
            in LevelRuntimeConfig config,
            float defectGateRoll,
            float categoryRoll,
            float groupRoll,
            float classRoll,
            out DefectCategory category,
            out DefectClass defectClass,
            out bool isBomb)
        {
            if (defectGateRoll >= Mathf.Clamp01(config.DefectRatio))
            {
                category = DefectCategory.None;
                defectClass = DefectClass.None;
                isBomb = false;
                return;
            }

            float hazardWeight = config.LevelNumber >= 18 ? Mathf.Max(0f, config.HazardWeight) : 0f;
            float bombWeight = config.LevelNumber >= 19 ? Mathf.Max(0f, config.BombWeight) : 0f;
            float totalSpecial = hazardWeight + bombWeight;
            if (totalSpecial > 1f)
            {
                hazardWeight /= totalSpecial;
                bombWeight /= totalSpecial;
            }

            if (categoryRoll < bombWeight)
            {
                category = DefectCategory.E;
                defectClass = DefectClass.C1;
                isBomb = true;
                return;
            }

            if (categoryRoll < bombWeight + hazardWeight)
            {
                category = DefectCategory.D;
                defectClass = DefectClass.C3;
                isBomb = false;
                return;
            }

            isBomb = false;
            category = groupRoll < 0.34f
                ? DefectCategory.A
                : (groupRoll < 0.67f ? DefectCategory.B : DefectCategory.C);

            float c3Weight = config.LevelNumber >= 18 ? Mathf.Clamp01(config.C3Weight) : 0f;
            float c2Weight = config.LevelNumber >= 7 ? Mathf.Clamp01(config.C2Weight) : 0f;
            if (c2Weight + c3Weight > 1f)
            {
                float sum = c2Weight + c3Weight;
                c2Weight /= sum;
                c3Weight /= sum;
            }

            if (classRoll < c3Weight)
            {
                defectClass = DefectClass.C3;
            }
            else if (classRoll < c3Weight + c2Weight)
            {
                defectClass = DefectClass.C2;
            }
            else
            {
                defectClass = DefectClass.C1;
            }
        }

        private void EnsureInitialized()
        {
            if (m_Initialized)
            {
                return;
            }

            m_Initialized = true;
            m_CachedReturnCallback = HandlePlateReturned;

            Transform parent = plateContainer != null ? plateContainer : transform;
            PlateController template = platePrefab;
            if (template == null)
            {
                m_FallbackTemplate = new GameObject("PlateTemplate [Fallback]");
                m_FallbackTemplate.SetActive(false);
                m_FallbackTemplate.transform.SetParent(parent, false);
                template = m_FallbackTemplate.AddComponent<PlateController>();
            }

            m_Pool = new ComponentPool<PlateController>(
                template,
                parent,
                defaultCapacity: Mathf.Max(8, prewarmCount),
                maxSize: DefaultPoolMaxSize,
                collectionCheck: true,
                autoToggleActive: true);

            m_Pool.Prewarm(Mathf.Max(1, prewarmCount));

            m_LaneTimers[0] = new FrequencyTimer(0.5f, false, false);
            m_LaneTimers[1] = new FrequencyTimer(0.5f, false, false);
            m_LaneTimers[2] = new FrequencyTimer(0.5f, false, false);

            m_LaneTimers[0].OnTick += SpawnLane0;
            m_LaneTimers[1].OnTick += SpawnLane1;
            m_LaneTimers[2].OnTick += SpawnLane2;
        }

        private void SpawnLane0() => SpawnNextForLane(0);
        private void SpawnLane1() => SpawnNextForLane(1);
        private void SpawnLane2() => SpawnNextForLane(2);

        private void HandlePlateReturned(PlateController plate)
        {
            ReleasePlate(plate);
        }

        private void ResolveCatalogVisuals(
            DishType dish,
            bool isDefective,
            out Sprite plateSprite,
            out Sprite dishSprite)
        {
            if (m_Catalog == null && ServiceLocator.HasGlobal)
            {
                ServiceLocator.Global.TryGet(out m_Catalog);
            }

            if (m_Catalog != null)
            {
                plateSprite = m_Catalog.GetPlateSprite();
                if (m_Catalog.TryGetDishVisuals(dish, out Sprite goodSprite, out Sprite defectSprite, out _))
                {
                    dishSprite = isDefective && defectSprite != null ? defectSprite : goodSprite;
                    return;
                }
            }

            plateSprite = null;
            dishSprite = null;
        }
    }
}
