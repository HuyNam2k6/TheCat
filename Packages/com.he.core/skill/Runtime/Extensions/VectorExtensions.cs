using UnityEngine;

namespace He.Core.Extensions
{
    public static class VectorExtensions
    {
        public static Vector3 With(this Vector3 vector, float? x = null, float? y = null, float? z = null)
        {
            return new Vector3(x ?? vector.x, y ?? vector.y, z ?? vector.z);
        }

        public static Vector3 Add(this Vector3 vector, float x = 0f, float y = 0f, float z = 0f)
        {
            return new Vector3(vector.x + x, vector.y + y, vector.z + z);
        }

        public static Vector3 Flat(this Vector3 vector) => new Vector3(vector.x, 0f, vector.z);

        public static bool InRangeOf(this Vector3 current, Vector3 target, float range)
        {
            return (current - target).sqrMagnitude <= range * range;
        }

        public static Vector2 ToVector2XZ(this Vector3 vector) => new Vector2(vector.x, vector.z);

        public static Vector3 ToVector3XZ(this Vector2 vector, float y = 0f) => new Vector3(vector.x, y, vector.y);

        public static Vector2 With(this Vector2 vector, float? x = null, float? y = null)
        {
            return new Vector2(x ?? vector.x, y ?? vector.y);
        }

        public static Vector2 Add(this Vector2 vector, float x = 0f, float y = 0f)
        {
            return new Vector2(vector.x + x, vector.y + y);
        }

        public static bool InRangeOf(this Vector2 current, Vector2 target, float range)
        {
            return (current - target).sqrMagnitude <= range * range;
        }
    }
}
