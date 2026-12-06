using System;
using System.Collections.Generic;
using He.Core.Patterns;
using UnityEngine;

namespace He.Core.Pooling
{
    /// <summary>
    /// Multi-prefab registry manager built on <see cref="ComponentPool{T}"/>.
    /// Allows spawning/despawning arbitrary prefabs without manually managing individual pools.
    /// </summary>
    [AddComponentMenu("He Core/Pooling/Prefab Pool Manager")]
    public class PrefabPoolManager : Singleton<PrefabPoolManager>
    {
        [SerializeField] private int defaultPoolCapacity = 16;
        [SerializeField] private int defaultMaxPoolSize = 128;

        private readonly Dictionary<GameObject, ComponentPool<PooledObject>> m_Pools = new(32);

        public void Prewarm(GameObject prefab, int count, int maxSize = -1)
        {
            if (prefab == null || count <= 0)
            {
                return;
            }

            ComponentPool<PooledObject> pool = GetOrCreatePool(prefab, count, maxSize > 0 ? maxSize : defaultMaxPoolSize);
            pool.Prewarm(count);
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            ComponentPool<PooledObject> pool = GetOrCreatePool(prefab, defaultPoolCapacity, defaultMaxPoolSize);
            PooledObject pooled = pool.Get(position, rotation, parent);
            return pooled.gameObject;
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            GameObject go = Spawn(prefab.gameObject, position, rotation, parent);
            return go.GetComponent<T>();
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (instance.TryGetComponent(out PooledObject pooled))
            {
                pooled.Release();
            }
            else
            {
                Destroy(instance);
            }
        }

        public void Despawn(Component component)
        {
            if (component != null)
            {
                Despawn(component.gameObject);
            }
        }

        public void DespawnAfter(GameObject instance, float delaySeconds)
        {
            if (instance == null)
            {
                return;
            }

            if (instance.TryGetComponent(out PooledObject pooled))
            {
                _ = pooled.ReleaseAfterAsync(delaySeconds);
            }
            else
            {
                Destroy(instance, delaySeconds);
            }
        }

        public void ReleaseAll()
        {
            foreach (KeyValuePair<GameObject, ComponentPool<PooledObject>> kvp in m_Pools)
            {
                kvp.Value.ReleaseAllActive();
            }
        }

        public void ClearAll()
        {
            foreach (KeyValuePair<GameObject, ComponentPool<PooledObject>> kvp in m_Pools)
            {
                kvp.Value.Dispose();
            }

            m_Pools.Clear();
        }

        protected override void OnDestroy()
        {
            ClearAll();
            base.OnDestroy();
        }

        private ComponentPool<PooledObject> GetOrCreatePool(GameObject prefab, int capacity, int maxSize)
        {
            if (m_Pools.TryGetValue(prefab, out ComponentPool<PooledObject> existing))
            {
                return existing;
            }

            var containerGo = new GameObject($"Pool [{prefab.name}]");
            containerGo.transform.SetParent(transform, false);

            ComponentPool<PooledObject> pool = null;
            Action<PooledObject> releaseCallback = pooled => pool?.Release(pooled);

            pool = new ComponentPool<PooledObject>(
                createFunc: () =>
                {
                    GameObject go = Instantiate(prefab, containerGo.transform);
                    if (!go.TryGetComponent(out PooledObject pooled))
                    {
                        pooled = go.AddComponent<PooledObject>();
                    }

                    pooled.BindReleaseAction(releaseCallback);
                    return pooled;
                },
                parent: containerGo.transform,
                defaultCapacity: capacity,
                maxSize: maxSize);

            m_Pools.Add(prefab, pool);
            return pool;
        }
    }
}
