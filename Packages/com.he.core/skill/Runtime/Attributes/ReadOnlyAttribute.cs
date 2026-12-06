using System;
using UnityEngine;

namespace He.Core.Attributes
{
    /// <summary>
    /// Renders the serialized field as read-only (non-editable) in the Unity Inspector.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ReadOnlyAttribute : PropertyAttribute
    {
    }
}
