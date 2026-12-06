using System;
using System.Threading;
using UnityEngine;

namespace He.Core.Pooling
{
    /// <summary>
    /// Attached automatically to objects spawned via <see cref="PrefabPoolManager"/>.
    /// Forwards <see cref="IPoolable"/> callbacks to sibling components with zero per-spawn allocation
    /// and supports safe Unity 6 <see cref="Awaitable"/> delayed despawn.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("He Core/Pooling/Pooled Object")]
    public class PooledObject : MonoBehaviour, IPoolable
    {
        private Action<PooledObject> m_ReleaseAction;
        private IPoolable[] m_Poolables;
        private int m_SpawnVersion;
        private bool m_IsSpawned;

        public bool IsSpawned => m_IsSpawned;
        public int SpawnVersion => m_SpawnVersion;

        private void Awake()
        {
            CachePoolables();
        }

        internal void BindReleaseAction(Action<PooledObject> releaseAction)
        {
            m_ReleaseAction = releaseAction;
        }

        public void OnSpawnFromPool()
        {
            if (m_Poolables == null)
            {
                CachePoolables();
            }

            m_SpawnVersion++;
            m_IsSpawned = true;

            for (int i = 0; i < m_Poolables.Length; i++)
            {
                m_Poolables[i].OnSpawnFromPool();
            }
        }

        public void OnReturnToPool()
        {
            m_SpawnVersion++;
            m_IsSpawned = false;

            if (m_Poolables == null)
            {
                return;
            }

            for (int i = 0; i < m_Poolables.Length; i++)
            {
                m_Poolables[i].OnReturnToPool();
            }
        }

        /// <summary>
        /// Immediately returns this object to its originating pool (or destroys it if unmanaged).
        /// </summary>
        public void Release()
        {
            if (!m_IsSpawned)
            {
                return;
            }

            if (m_ReleaseAction != null)
            {
                m_ReleaseAction.Invoke(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Releases this object after <paramref name="delaySeconds"/> using Unity 6 <see cref="Awaitable"/>.
        /// Generation-guarded so manual early release + respawn will never be canceled or prematurely despawned.
        /// </summary>
        public async Awaitable ReleaseAfterAsync(float delaySeconds, CancellationToken cancellationToken = default)
        {
            int capturedVersion = m_SpawnVersion;
            if (delaySeconds > 0f)
            {
                try
                {
                    if (cancellationToken.CanBeCanceled)
                    {
                        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                            destroyCancellationToken,
                            cancellationToken);
                        await Awaitable.WaitForSecondsAsync(delaySeconds, linkedCts.Token);
                    }
                    else
                    {
                        await Awaitable.WaitForSecondsAsync(delaySeconds, destroyCancellationToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            if (this == null || !m_IsSpawned || m_SpawnVersion != capturedVersion)
            {
                return;
            }

            Release();
        }

        private void CachePoolables()
        {
            IPoolable[] all = GetComponents<IPoolable>();
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (!ReferenceEquals(all[i], this))
                {
                    count++;
                }
            }

            if (count == 0)
            {
                m_Poolables = Array.Empty<IPoolable>();
                return;
            }

            m_Poolables = new IPoolable[count];
            int idx = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (!ReferenceEquals(all[i], this))
                {
                    m_Poolables[idx++] = all[i];
                }
            }
        }
    }
}
