using System;

namespace He.Core.Attributes
{
    /// <summary>
    /// Exposes a parameterless method on any <see cref="UnityEngine.MonoBehaviour"/> or
    /// <see cref="UnityEngine.ScriptableObject"/> as a clickable button in the Unity Inspector.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class InspectorButtonAttribute : Attribute
    {
        public string Label { get; }
        public bool PlayModeOnly { get; }

        public InspectorButtonAttribute(string label = null, bool playModeOnly = false)
        {
            Label = label;
            PlayModeOnly = playModeOnly;
        }
    }
}
