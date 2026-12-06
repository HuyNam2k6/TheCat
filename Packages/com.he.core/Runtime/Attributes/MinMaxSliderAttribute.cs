using System;
using UnityEngine;

namespace He.Core.Attributes
{
    /// <summary>
    /// Draws a dual-handle min/max range slider in the Inspector for <see cref="Vector2"/> or <see cref="Vector2Int"/> fields.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class MinMaxSliderAttribute : PropertyAttribute
    {
        public float Min { get; }
        public float Max { get; }

        public MinMaxSliderAttribute(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }
}
