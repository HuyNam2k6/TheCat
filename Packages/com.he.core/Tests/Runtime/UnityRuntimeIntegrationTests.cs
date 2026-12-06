using He.Core.Events;
using He.Core.Pooling;
using NUnit.Framework;
using UnityEngine;

namespace He.Core.Tests
{
    public class UnityRuntimeIntegrationTests
    {
        private sealed class DummyPoolable : MonoBehaviour, IPoolable
        {
            public int SpawnCalls { get; private set; }
            public int ReturnCalls { get; private set; }

            public void OnSpawnFromPool() => SpawnCalls++;
            public void OnReturnToPool() => ReturnCalls++;
        }

        [Test]
        public void ScriptableObjectEventChannels_InvokeAndUnsubscribeCleanly()
        {
            var voidChannel = ScriptableObject.CreateInstance<VoidEventChannelSO>();
            var intChannel = ScriptableObject.CreateInstance<IntEventChannelSO>();

            try
            {
                int voidCount = 0;
                int intTotal = 0;

                void OnVoid() => voidCount++;
                void OnInt(int v) => intTotal += v;

                voidChannel.RegisterListener(OnVoid);
                intChannel.RegisterListener(OnInt);

                voidChannel.Raise();
                intChannel.Raise(25);

                Assert.That(voidCount, Is.EqualTo(1));
                Assert.That(intTotal, Is.EqualTo(25));
                Assert.That(intChannel.LastValue, Is.EqualTo(25));

                voidChannel.UnregisterListener(OnVoid);
                intChannel.UnregisterListener(OnInt);

                voidChannel.Raise();
                intChannel.Raise(50);

                Assert.That(voidCount, Is.EqualTo(1));
                Assert.That(intTotal, Is.EqualTo(25));
            }
            finally
            {
                Object.DestroyImmediate(voidChannel);
                Object.DestroyImmediate(intChannel);
            }
        }

        [Test]
        public void ComponentPool_PrewarmGetReleaseAndReleaseAllActive_TracksCountsAndCallbacks()
        {
            var root = new GameObject("PoolTestRoot");
            ComponentPool<DummyPoolable> pool = null;

            try
            {
                pool = new ComponentPool<DummyPoolable>(
                    createFunc: () => new GameObject("PooledItem").AddComponent<DummyPoolable>(),
                    parent: root.transform,
                    defaultCapacity: 4,
                    maxSize: 16);

                pool.Prewarm(3);
                Assert.That(pool.CountInactive, Is.EqualTo(3));
                Assert.That(pool.CountActive, Is.EqualTo(0));

                DummyPoolable a = pool.Get();
                DummyPoolable b = pool.Get();

                Assert.That(pool.CountActive, Is.EqualTo(2));
                Assert.That(a.gameObject.activeSelf, Is.True);
                Assert.That(a.SpawnCalls, Is.GreaterThanOrEqualTo(1));

                Assert.That(pool.Release(a), Is.True);
                Assert.That(pool.Release(a), Is.False); // duplicate release safely ignored
                Assert.That(a.gameObject.activeSelf, Is.False);
                Assert.That(pool.CountActive, Is.EqualTo(1));

                pool.ReleaseAllActive();
                Assert.That(pool.CountActive, Is.EqualTo(0));
                Assert.That(b.gameObject.activeSelf, Is.False);
            }
            finally
            {
                pool?.Dispose();
                Object.DestroyImmediate(root);
            }
        }
    }
}
