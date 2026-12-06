using He.Core.StateMachines;
using NUnit.Framework;

namespace He.Core.Tests
{
    public class StateMachineTests
    {
        private sealed class CountingState : BaseState
        {
            public int EnterCount { get; private set; }
            public int UpdateCount { get; private set; }
            public int FixedUpdateCount { get; private set; }
            public int ExitCount { get; private set; }

            public override void OnEnter() => EnterCount++;
            public override void OnUpdate(float deltaTime) => UpdateCount++;
            public override void OnFixedUpdate(float fixedDeltaTime) => FixedUpdateCount++;
            public override void OnExit() => ExitCount++;
        }

        private sealed class StateA : BaseState { }
        private sealed class StateB : BaseState { }
        private sealed class DeadState : BaseState { }

        [Test]
        public void DirectedTransition_SwitchesStatesAndFiresLifecycleHooks()
        {
            var fsm = new StateMachine();
            var idle = new CountingState();
            var move = new StateB();
            bool shouldMove = false;

            IState changedFrom = null;
            IState changedTo = null;
            fsm.OnStateChanged += (prev, next) =>
            {
                changedFrom = prev;
                changedTo = next;
            };

            fsm.AddTransition(idle, move, () => shouldMove);
            fsm.SetState(idle);
            fsm.Update(0.016f);
            fsm.FixedUpdate(0.02f);

            Assert.That(fsm.CurrentState, Is.SameAs(idle));
            Assert.That(idle.EnterCount, Is.EqualTo(1));
            Assert.That(idle.UpdateCount, Is.EqualTo(1));
            Assert.That(idle.FixedUpdateCount, Is.EqualTo(1));

            shouldMove = true;
            fsm.Update(0.016f);

            Assert.That(fsm.CurrentState, Is.SameAs(move));
            Assert.That(idle.ExitCount, Is.EqualTo(1));
            Assert.That(changedFrom, Is.SameAs(idle));
            Assert.That(changedTo, Is.SameAs(move));
        }

        [Test]
        public void TriggerPredicate_FiresOnceAndAutoResets()
        {
            var fsm = new StateMachine();
            var stateA = new StateA();
            var stateB = new StateB();
            var trigger = new TriggerPredicate();

            fsm.AddTransition(stateA, stateB, trigger);
            fsm.SetState(stateA);
            fsm.Update(0.016f);
            Assert.That(fsm.CurrentState, Is.SameAs(stateA));

            trigger.Trigger();
            Assert.That(trigger.IsPending, Is.True);

            fsm.Update(0.016f);
            Assert.That(fsm.CurrentState, Is.SameAs(stateB));
            Assert.That(trigger.IsPending, Is.False);
        }

        [Test]
        public void AnyTransition_OverridesCurrentState()
        {
            var fsm = new StateMachine();
            var stateA = new StateA();
            var dead = new DeadState();
            bool isDead = false;

            fsm.AddAnyTransition(dead, () => isDead);
            fsm.SetState(stateA);
            fsm.Update(0.016f);
            Assert.That(fsm.CurrentState, Is.SameAs(stateA));

            isDead = true;
            fsm.Update(0.016f);
            Assert.That(fsm.CurrentState, Is.SameAs(dead));
        }
    }
}
