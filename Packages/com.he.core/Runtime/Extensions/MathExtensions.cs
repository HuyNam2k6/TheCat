using System;
using UnityEngine;

namespace He.Core.Extensions
{
    public static class MathExtensions
    {
        public static float Remap(this float value, float inMin, float inMax, float outMin, float outMax)
        {
            if (Math.Abs(inMax - inMin) < 1e-6f)
            {
                return outMin;
            }

            float t = (value - inMin) / (inMax - inMin);
            return outMin + (outMax - outMin) * t;
        }

        public static float RemapClamped(this float value, float inMin, float inMax, float outMin, float outMax)
        {
            if (Math.Abs(inMax - inMin) < 1e-6f)
            {
                return outMin;
            }

            float t = Math.Clamp((value - inMin) / (inMax - inMin), 0f, 1f);
            return outMin + (outMax - outMin) * t;
        }

        public static bool Approx(this float a, float b, float epsilon = 1e-5f)
        {
            return Math.Abs(a - b) <= epsilon;
        }

        /// <summary>
        /// Frame-rate independent exponential smoothing toward <paramref name="target"/>.
        /// Higher <paramref name="lambda"/> converges faster.
        /// </summary>
        public static float Damp(float current, float target, float lambda, float deltaTime)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * deltaTime));
        }

        public static Vector3 Damp(Vector3 current, Vector3 target, float lambda, float deltaTime)
        {
            return Vector3.Lerp(current, target, 1f - Mathf.Exp(-lambda * deltaTime));
        }

        public static Quaternion Damp(Quaternion current, Quaternion target, float lambda, float deltaTime)
        {
            return Quaternion.Slerp(current, target, 1f - Mathf.Exp(-lambda * deltaTime));
        }
    }
}
