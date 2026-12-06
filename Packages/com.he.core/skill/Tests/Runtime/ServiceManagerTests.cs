using System;
using He.Core.Patterns;
using NUnit.Framework;

namespace He.Core.Tests
{
    public class ServiceManagerTests
    {
        private interface IFooService { int Value { get; } }
        private sealed class FooService : IFooService { public int Value { get; } public FooService(int v) => Value = v; }

        [Test]
        public void RegisterAndGet_ReturnsRegisteredInstance()
        {
            var manager = new ServiceManager();
            var foo = new FooService(42);

            manager.Register<IFooService>(foo);

            Assert.That(manager.Contains<IFooService>(), Is.True);
            Assert.That(manager.TryGet(out IFooService resolved), Is.True);
            Assert.That(resolved, Is.SameAs(foo));
            Assert.That(manager.Get<IFooService>().Value, Is.EqualTo(42));
        }

        [Test]
        public void Register_WithOverwriteTrue_ReplacesService()
        {
            var manager = new ServiceManager();
            var first = new FooService(1);
            var second = new FooService(2);

            manager.Register<IFooService>(first);
            manager.Register<IFooService>(second, overwrite: true);

            Assert.That(manager.Get<IFooService>(), Is.SameAs(second));
        }

        [Test]
        public void Get_UnregisteredService_ThrowsInvalidOperationException()
        {
            var manager = new ServiceManager();
            Assert.Throws<InvalidOperationException>(() => manager.Get<IFooService>());
        }

        [Test]
        public void Unregister_RemovesService()
        {
            var manager = new ServiceManager();
            manager.Register<IFooService>(new FooService(7));

            Assert.That(manager.Unregister<IFooService>(), Is.True);
            Assert.That(manager.Contains<IFooService>(), Is.False);
            Assert.That(manager.TryGet<IFooService>(out _), Is.False);
        }

        [Test]
        public void RegisterByType_WithInvalidImplementation_ThrowsArgumentException()
        {
            var manager = new ServiceManager();
            Assert.Throws<ArgumentException>(() => manager.Register(typeof(IFooService), "not-a-foo"));
        }
    }
}
