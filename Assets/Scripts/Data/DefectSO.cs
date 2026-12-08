using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    [CreateAssetMenu(fileName = "Defect", menuName = "Ottershi/Data/Defect")]
    public class DefectSO : ScriptableObject
    {
        [Header("Classification")]
        [SerializeField] private DefectCategory category;
        [SerializeField] private DefectClass defectClass;
        [SerializeField] private string defectId;
        [SerializeField] private string displayName;
        [TextArea(2, 3)]
        [SerializeField] private string description;

        [Header("Spawn & Hazard Rules")]
        [SerializeField] private int minLevel = 1;
        [SerializeField] private bool isBomb;
        [SerializeField] private float bombFuseSeconds = 8f;

        [Header("Penalties (when served or exploded)")]
        [SerializeField] private int hygienePenalty = 30;
        [SerializeField] private int goldPenalty = 50;
        [SerializeField] private bool breaksCombo = true;

        [Header("Visuals")]
        [SerializeField] private Color magnifierHighlightColor = ColorSushiPalette.DeepMaroon;

        public DefectCategory Category => category;
        public DefectClass DefectClass => defectClass;
        public string DefectId => defectId;
        public string DisplayName => displayName;
        public string Description => description;
        public int MinLevel => minLevel;
        public bool IsBomb => isBomb;
        public float BombFuseSeconds => bombFuseSeconds;
        public int HygienePenalty => hygienePenalty;
        public int GoldPenalty => goldPenalty;
        public bool BreaksCombo => breaksCombo;
        public Color MagnifierHighlightColor => magnifierHighlightColor;

        public void Initialize(
            DefectCategory cat,
            DefectClass cls,
            string id,
            string title,
            string desc,
            int minimumLevel,
            int hygieneLoss,
            int goldLoss,
            bool comboBreak = true,
            bool bomb = false,
            float fuseSeconds = 8f)
        {
            category = cat;
            defectClass = cls;
            defectId = id;
            displayName = title;
            description = desc;
            minLevel = minimumLevel;
            hygienePenalty = hygieneLoss;
            goldPenalty = goldLoss;
            breaksCombo = comboBreak;
            isBomb = bomb;
            bombFuseSeconds = fuseSeconds;
            magnifierHighlightColor = ColorSushiPalette.DeepMaroon;
        }
    }
}
