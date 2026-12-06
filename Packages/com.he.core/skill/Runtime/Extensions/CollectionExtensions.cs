using System;
using System.Collections.Generic;

namespace He.Core.Extensions
{
    public static class CollectionExtensions
    {
        public static bool IsNullOrEmpty<T>(this ICollection<T> collection)
        {
            return collection == null || collection.Count == 0;
        }

        /// <summary>
        /// Zero-GC in-place Fisher-Yates shuffle.
        /// </summary>
        public static void Shuffle<T>(this IList<T> list, Random rng = null)
        {
            if (list == null || list.Count <= 1)
            {
                return;
            }

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(0, i + 1) : UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public static T GetRandom<T>(this IReadOnlyList<T> list, Random rng = null)
        {
            if (list == null || list.Count == 0)
            {
                throw new InvalidOperationException("Cannot pick a random element from a null or empty list.");
            }

            int index = rng != null ? rng.Next(0, list.Count) : UnityEngine.Random.Range(0, list.Count);
            return list[index];
        }

        public static bool TryGetRandom<T>(this IReadOnlyList<T> list, out T item, Random rng = null)
        {
            if (list == null || list.Count == 0)
            {
                item = default;
                return false;
            }

            int index = rng != null ? rng.Next(0, list.Count) : UnityEngine.Random.Range(0, list.Count);
            item = list[index];
            return true;
        }
    }
}
