using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace He.Core.Pooling
{
    /// <summary>
    /// Zero-GC generic Component pool built on Unity's native <see cref="ObjectPool{T}"/>.
    /// Supports prewarming, active-instance tracking, and automatic <see cref="IPoolable"/> callbacks.
    /// </summary>
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
        private readonly ObjectPool<T> m_Pool;
        private readonly Transform m_DefaultParent;
        private readonly HashSet<T> m_ActiveInstances;
        private readonly List<T> m_ReleaseBuffer;
        private readonly bool m_AutoToggleActive;
        private bool m_Disposed;

        public int CountAll => m_Pool.CountAll;
        public int CountActive => m_Pool.CountActive;
        public int CountInactive => m_Pool.CountInactive;

        /// <summary>
        /// Creates a pool that clones <paramref name="prefab"/>.
        /// </summary>
        public ComponentPool(
            T prefab,
            Transform parent = null,
            int defaultCapacity = 16,
            int maxSize = 128,
            bool collectionCheck = true,
            bool autoToggleActive = true)
            : this(
                prefab != null
                    ? () => UnityEngine.Object.Instantiate(prefab, parent)
                    : throw new ArgumentNullException(nameof(prefab)),
                parent,
                defaultCapacity,
                maxSize,
                collectionCheck,
                autoToggleActive)
        {
        }

        /// <summary>
        /// Creates a pool using a custom factory delegate (useful when no prefab asset is needed).
        /// </summary>
        public ComponentPool(
            Func<T> createFunc,
            Transform parent = null,
            int defaultCapacity = 16,
            int maxSize = 128,
            bool collectionCheck = true,
            bool autoToggleActive = true)
        {
            if (createFunc == null)
            {
                throw new ArgumentNullException(nameof(createFunc));
            }

            m_DefaultParent = parent;
            m_AutoToggleActive = autoToggleActive;
            m_ActiveInstances = new HashSet<T>();
            m_ReleaseBuffer = new List<T>(Mathf.Max(4, defaultCapacity));

            m_Pool = new ObjectPool<T>(
                createFunc: () =>
                {
                    T instance = createFunc();
                    if (m_DefaultParent != null && instance.transform.parent != m_DefaultParent)
                    {
                        instance.transform.SetParent(m_DefaultParent, false);
                    }

                    if (m_AutoToggleActive && instance.gameObject.activeSelf)
                    {
                        instance.gameObject.SetActive(false);
                    }

                    return instance;
                },
                actionOnGet: HandleGet,
                actionOnRelease: HandleRelease,
                actionOnDestroy: HandleDestroy,
                collectionCheck: collectionCheck,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize);
        }

        /// <summary>
        /// Pre-instantiates <paramref name="count"/> inactive instances ahead of gameplay to avoid frame spikes.
        /// </summary>
        public void Prewarm(int count)
        {
            ThrowIfDisposed();
            if (count <= 0)
            {
                return;
            }

            m_ReleaseBuffer.Clear();
            for (int i = 0; i < count; i++)
            {
                m_ReleaseBuffer.Add(m_Pool.Get());
            }

            for (int i = 0; i < m_ReleaseBuffer.Count; i++)
            {
                m_Pool.Release(m_ReleaseBuffer[i]);
            }

            m_ReleaseBuffer.Clear();
        }

        public T Get()
        {
            ThrowIfDisposed();
            return m_Pool.Get();
        }

        public T Get(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            ThrowIfDisposed();
            T instance = m_Pool.Get();
            Transform tr = instance.transform;

            if (parent != null)
            {
                tr.SetParent(parent, false);
            }

            tr.SetPositionAndRotation(position, rotation);
            return instance;
        }

        public bool Release(T instance)
        {
            if (m_Disposed || instance == null)
            {
                return false;
            }

            if (!m_ActiveInstances.Contains(instance))
            {
                return false;
            }

            m_Pool.Release(instance);
            return true;
        }

        /// <summary>
        /// Safely returns all currently active instances back to the pool.
        /// </summary>
        public void ReleaseAllActive()
        {
            if (m_Disposed || m_ActiveInstances.Count == 0)
            {
                return;
            }

            m_ReleaseBuffer.Clear();
            foreach (T item in m_ActiveInstances)
            {
                if (item != null)
                {
                    m_ReleaseBuffer.Add(item);
                }
            }

            for (int i = 0; i < m_ReleaseBuffer.Count; i++)
            {
                Release(m_ReleaseBuffer[i]);
            }

            m_ReleaseBuffer.Clear();
            m_ActiveInstances.Clear();
        }

        public void Clear()
        {
            m_ActiveInstances.Clear();
            m_ReleaseBuffer.Clear();
            m_Pool.Clear();
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            Clear();
        }

        private void HandleGet(T instance)
        {
            m_ActiveInstances.Add(instance);

            if (m_AutoToggleActive && !instance.gameObject.activeSelf)
            {
                instance.gameObject.SetActive(true);
            }

            if (instance is IPoolable poolable)
            {
                poolable.OnSpawnFromPool();
            }
        }

        private void HandleRelease(T instance)
        {
            m_ActiveInstances.Remove(instance);

            if (instance == null)
            {
                return;
            }

            if (instance is IPoolable poolable)
            {
                poolable.OnReturnToPool();
            }

            if (m_AutoToggleActive && instance.gameObject.activeSelf)
            {
                instance.gameObject.SetActive(false);
            }

            if (m_DefaultParent != null && instance.transform.parent != m_DefaultParent)
            {
                instance.transform.SetParent(m_DefaultParent, false);
            }
        }

        private void HandleDestroy(T instance)
        {
            m_ActiveInstances.Remove(instance);
            if (instance != null)
            {
                UnityEngine.Object.Destroy(instance.gameObject);
            }
        }

        private void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ComponentPool<T>));
            }
        }
    }
}
