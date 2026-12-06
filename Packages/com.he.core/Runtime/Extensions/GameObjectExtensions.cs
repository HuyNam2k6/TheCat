using UnityEngine;

namespace He.Core.Extensions
{
    public static class GameObjectExtensions
    {
        public static T GetOrAdd<T>(this GameObject gameObject) where T : Component
        {
            if (gameObject.TryGetComponent(out T component))
            {
                return component;
            }

            return gameObject.AddComponent<T>();
        }

        /// <summary>
        /// Converts a destroyed Unity <see cref="Object"/> into a true C# <c>null</c>
        /// so null-conditional (<c>?.</c>) and null-coalescing (<c>??</c>) operators work safely.
        /// </summary>
        public static T OrNull<T>(this T obj) where T : Object => obj ? obj : null;

        public static void SetLayersRecursively(this GameObject gameObject, int layer)
        {
            gameObject.layer = layer;
            Transform tr = gameObject.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                tr.GetChild(i).gameObject.SetLayersRecursively(layer);
            }
        }
    }
}
