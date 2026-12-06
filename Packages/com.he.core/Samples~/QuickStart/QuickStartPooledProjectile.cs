using He.Core.Pooling;
using UnityEngine;

namespace He.Core.Samples
{
    /// <summary>
    /// Example pooled prefab component implementing <see cref="IPoolable"/>.
    /// </summary>
    public class QuickStartPooledProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float speed = 12f;
        [SerializeField] private float lifetimeSeconds = 2f;

        private void Update()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        public void OnSpawnFromPool()
        {
            PrefabPoolManager.Instance.DespawnAfter(gameObject, lifetimeSeconds);
        }

        public void OnReturnToPool()
        {
            // Reset trails, velocities, or status flags here with zero allocations.
        }
    }
}
