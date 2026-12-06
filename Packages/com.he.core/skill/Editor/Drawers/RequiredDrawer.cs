using He.Core.Attributes;
using UnityEditor;
using UnityEngine;

namespace He.Core.Editor
{
    [CustomPropertyDrawer(typeof(RequiredAttribute))]
    public sealed class RequiredDrawer : PropertyDrawer
    {
        private const float HelpBoxHeight = 24f;
        private const float Spacing = 2f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float baseHeight = EditorGUI.GetPropertyHeight(property, label, true);
            return IsMissingValue(property) ? baseHeight + HelpBoxHeight + Spacing : baseHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            bool missing = IsMissingValue(property);
            float fieldHeight = EditorGUI.GetPropertyHeight(property, label, true);
            var fieldRect = new Rect(position.x, position.y, position.width, fieldHeight);

            Color previousColor = GUI.color;
            if (missing)
            {
                GUI.color = new Color(1f, 0.55f, 0.55f, 1f);
            }

            EditorGUI.PropertyField(fieldRect, property, label, true);
            GUI.color = previousColor;

            if (missing)
            {
                var requiredAttr = (RequiredAttribute)attribute;
                string message = string.IsNullOrEmpty(requiredAttr.Message)
                    ? $"{label.text} is required and cannot be empty."
                    : requiredAttr.Message;

                var helpRect = new Rect(position.x, position.y + fieldHeight + Spacing, position.width, HelpBoxHeight);
                EditorGUI.HelpBox(helpRect, message, MessageType.Error);
            }
        }

        private static bool IsMissingValue(SerializedProperty property)
        {
            return property.propertyType switch
            {
                SerializedPropertyType.ObjectReference => property.objectReferenceValue == null,
                SerializedPropertyType.String => string.IsNullOrWhiteSpace(property.stringValue),
                SerializedPropertyType.ManagedReference => property.managedReferenceValue == null,
                _ => false
            };
        }
    }
}
