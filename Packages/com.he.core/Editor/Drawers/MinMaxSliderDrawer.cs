using He.Core.Attributes;
using UnityEditor;
using UnityEngine;

namespace He.Core.Editor
{
    [CustomPropertyDrawer(typeof(MinMaxSliderAttribute))]
    public sealed class MinMaxSliderDrawer : PropertyDrawer
    {
        private const float NumberFieldWidth = 48f;
        private const float Padding = 4f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var rangeAttr = (MinMaxSliderAttribute)attribute;

            if (property.propertyType != SerializedPropertyType.Vector2 &&
                property.propertyType != SerializedPropertyType.Vector2Int)
            {
                EditorGUI.HelpBox(position, "[MinMaxSlider] only supports Vector2 and Vector2Int.", MessageType.Warning);
                return;
            }

            EditorGUI.BeginProperty(position, label, property);
            Rect contentRect = EditorGUI.PrefixLabel(position, label);

            var minFieldRect = new Rect(contentRect.x, contentRect.y, NumberFieldWidth, contentRect.height);
            var maxFieldRect = new Rect(contentRect.xMax - NumberFieldWidth, contentRect.y, NumberFieldWidth, contentRect.height);
            float sliderX = minFieldRect.xMax + Padding;
            float sliderWidth = Mathf.Max(20f, maxFieldRect.x - Padding - sliderX);
            var sliderRect = new Rect(sliderX, contentRect.y, sliderWidth, contentRect.height);

            if (property.propertyType == SerializedPropertyType.Vector2)
            {
                Vector2 val = property.vector2Value;
                float minVal = val.x;
                float maxVal = val.y;

                EditorGUI.BeginChangeCheck();
                minVal = EditorGUI.FloatField(minFieldRect, minVal);
                EditorGUI.MinMaxSlider(sliderRect, ref minVal, ref maxVal, rangeAttr.Min, rangeAttr.Max);
                maxVal = EditorGUI.FloatField(maxFieldRect, maxVal);
                if (EditorGUI.EndChangeCheck())
                {
                    minVal = Mathf.Clamp(minVal, rangeAttr.Min, rangeAttr.Max);
                    maxVal = Mathf.Clamp(maxVal, minVal, rangeAttr.Max);
                    property.vector2Value = new Vector2(minVal, maxVal);
                }
            }
            else
            {
                Vector2Int val = property.vector2IntValue;
                float minVal = val.x;
                float maxVal = val.y;

                EditorGUI.BeginChangeCheck();
                int minInt = EditorGUI.IntField(minFieldRect, val.x);
                minVal = minInt;
                EditorGUI.MinMaxSlider(sliderRect, ref minVal, ref maxVal, rangeAttr.Min, rangeAttr.Max);
                int maxInt = EditorGUI.IntField(maxFieldRect, Mathf.RoundToInt(maxVal));
                if (EditorGUI.EndChangeCheck())
                {
                    int clampedMin = Mathf.Clamp(Mathf.RoundToInt(minVal), Mathf.RoundToInt(rangeAttr.Min), Mathf.RoundToInt(rangeAttr.Max));
                    int clampedMax = Mathf.Clamp(maxInt, clampedMin, Mathf.RoundToInt(rangeAttr.Max));
                    property.vector2IntValue = new Vector2Int(clampedMin, clampedMax);
                }
            }

            EditorGUI.EndProperty();
        }
    }
}
