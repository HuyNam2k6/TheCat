using He.Core.Events;
using NUnit.Framework;

namespace He.Core.Tests
{
    public class EventBusTests
    {
        private readonly struct TestValueEvent : IEvent
        {
            public readonly int Value;
            public TestValueEvent(int value) => Value = value;
        }

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAllBuses();
        }

        [TearDown]
        public void TearDown()
        {
            EventBusRegistry.ClearAllBuses();
        }

        [Test]
        public void RegisterAndRaise_InvokesPayloadAndNoArgsListeners()
        {
            int received = 0;
            int noArgCount = 0;

            var binding = new EventBinding<TestValueEvent>(e => received += e.Value);
            binding.Add(() => noArgCount++);

            EventBus<TestValueEvent>.Register(binding);
            EventBus<TestValueEvent>.Raise(new TestValueEvent(15));

            Assert.That(received, Is.EqualTo(15));
            Assert.That(noArgCount, Is.EqualTo(1));

            EventBus<TestValueEvent>.Deregister(binding);
            EventBus<TestValueEvent>.Raise(new TestValueEvent(10));

            Assert.That(received, Is.EqualTo(15));
        }

        [Test]
        public void Raise_WhenListenerDeregistersSelfOrOtherDuringRaise_DoesNotThrowAndSkipsRemoved()
        {
            int secondCalls = 0;
            EventBinding<TestValueEvent> second = null;
            EventBinding<TestValueEvent> first = null;

            first = new EventBinding<TestValueEvent>(_ =>
            {
                EventBus<TestValueEvent>.Deregister(first);
                EventBus<TestValueEvent>.Deregister(second);
            });
            second = new EventBinding<TestValueEvent>(_ => secondCalls++);

            EventBus<TestValueEvent>.Register(first);
            EventBus<TestValueEvent>.Register(second);

            Assert.DoesNotThrow(() => EventBus<TestValueEvent>.Raise(new TestValueEvent(1)));
            Assert.That(secondCalls, Is.EqualTo(0));
            Assert.That(EventBus<TestValueEvent>.BindingCount, Is.EqualTo(0));
        }

        [Test]
        public void Raise_NestedReentrantRaise_DeliversAllEventsSafely()
        {
            int sum = 0;
            bool triggeredNested = false;
            var binding = new EventBinding<TestValueEvent>(e =>
            {
                sum += e.Value;
                if (!triggeredNested)
                {
                    triggeredNested = true;
                    EventBus<TestValueEvent>.Raise(new TestValueEvent(100));
                }
            });

            EventBus<TestValueEvent>.Register(binding);
            EventBus<TestValueEvent>.Raise(new TestValueEvent(5));

            Assert.That(sum, Is.EqualTo(105));
        }

        [Test]
        public void ClearAllBuses_RemovesBindingsAcrossActiveBuses()
        {
            var binding = new EventBinding<TestValueEvent>(_ => { });
            EventBus<TestValueEvent>.Register(binding);

            Assert.That(EventBus<TestValueEvent>.BindingCount, Is.EqualTo(1));
            EventBusRegistry.ClearAllBuses();
            Assert.That(EventBus<TestValueEvent>.BindingCount, Is.EqualTo(0));
        }
    }
}
