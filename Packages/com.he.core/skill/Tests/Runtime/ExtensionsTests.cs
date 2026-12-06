using System;
using System.Collections.Generic;
using He.Core.Extensions;
using NUnit.Framework;
using UnityEngine;

namespace He.Core.Tests
{
    public class ExtensionsTests
    {
        [Test]
        public void VectorExtensions_TransformAndRangeChecks_WorkAccurately()
        {
            var v = new Vector3(1f, 5f, 3f);

            Assert.That(v.With(y: 0f), Is.EqualTo(new Vector3(1f, 0f, 3f)));
            Assert.That(v.Add(x: 2f, z: -1f), Is.EqualTo(new Vector3(3f, 5f, 2f)));
            Assert.That(v.Flat(), Is.EqualTo(new Vector3(1f, 0f, 3f)));
            Assert.That(v.ToVector2XZ(), Is.EqualTo(new Vector2(1f, 3f)));
            Assert.That(new Vector2(4f, 6f).ToVector3XZ(2f), Is.EqualTo(new Vector3(4f, 2f, 6f)));

            Assert.That(Vector3.zero.InRangeOf(new Vector3(3f, 4f, 0f), 5f), Is.True);
            Assert.That(Vector3.zero.InRangeOf(new Vector3(3f, 4f, 0f), 4.9f), Is.False);
        }

        [Test]
        public void CollectionExtensions_ShuffleAndRandom_PreserveElements()
        {
            var list = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
            var rng = new System.Random(12345);

            list.Shuffle(rng);
            Assert.That(list.Count, Is.EqualTo(8));
            for (int i = 1; i <= 8; i++)
            {
                Assert.That(list.Contains(i), Is.True);
            }

            Assert.That(list.TryGetRandom(out int picked, rng), Is.True);
            Assert.That(picked, Is.InRange(1, 8));

            var empty = new List<int>();
            Assert.That(empty.IsNullOrEmpty(), Is.True);
            Assert.That(empty.TryGetRandom(out _, rng), Is.False);
        }

        [Test]
        public void MathExtensions_RemapAndDamp_ReturnExpectedValues()
        {
            Assert.That(5f.Remap(0f, 10f, 0f, 100f), Is.EqualTo(50f).Within(0.001f));
            Assert.That(15f.RemapClamped(0f, 10f, 0f, 100f), Is.EqualTo(100f).Within(0.001f));
            Assert.That(1.000001f.Approx(1f), Is.True);

            float damped = MathExtensions.Damp(0f, 10f, lambda: 5f, deltaTime: 0.1f);
            Assert.That(damped, Is.GreaterThan(0f).And.LessThan(10f));
        }

        [Test]
        public void LayerMaskExtensions_ChecksLayerMembership()
        {
            LayerMask mask = 1 << 6;
            Assert.That(mask.Contains(6), Is.True);
            Assert.That(mask.Contains(5), Is.False);
        }
    }
}
