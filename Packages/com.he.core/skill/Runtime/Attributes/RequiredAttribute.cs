using System;
using UnityEngine;

namespace He.Core.Attributes
{
    /// <summary>
    /// Highlights null/empty serialized references in the Unity Inspector with a visible warning.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RequiredAttribute : PropertyAttribute
    {
        public string Message { get; }

        public RequiredAttribute(string message = null)
        {
            Message = message;
        }
    }
}
