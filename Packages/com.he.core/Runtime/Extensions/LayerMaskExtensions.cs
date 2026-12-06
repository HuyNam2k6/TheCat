using UnityEngine;

namespace He.Core.Extensions
{
    public static class LayerMaskExtensions
    {
        public static bool Contains(this LayerMask mask, int layer)
        {
            return (mask.value & (1 << layer)) != 0;
        }

        public static bool Contains(this LayerMask mask, GameObject gameObject)
        {
            return gameObject != null && mask.Contains(gameObject.layer);
        }
    }
}
