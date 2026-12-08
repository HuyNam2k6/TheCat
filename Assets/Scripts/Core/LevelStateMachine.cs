using He.Core.Events;
using He.Core.StateMachines;

namespace Ottershi.Core
{
    public sealed class LevelStateMachine
    {
        private abstract class PhaseState : BaseState
        {
            public abstract LevelPhase Phase { get; }
        }

        private sealed class IntroCutsceneState : PhaseState { public override LevelPhase Phase => LevelPhase.IntroCutscene; }
        private sealed class PlayingState : PhaseState { public override LevelPhase Phase => LevelPhase.Playing; }
        private sealed class FrenzyState : PhaseState { public override LevelPhase Phase => LevelPhase.Frenzy; }
        private sealed class PausedState : PhaseState { public override LevelPhase Phase => LevelPhase.Paused; }
        private sealed class ResultState : PhaseState { public override LevelPhase Phase => LevelPhase.Result; }

        private readonly StateMachine m_Machine;
        private readonly PhaseState[] m_States;
        private int m_LevelNumber;

        public LevelPhase CurrentPhase { get; private set; } = LevelPhase.Result;
        public LevelPhase PreviousPhase { get; private set; } = LevelPhase.Result;
        public LevelPhase LastActiveGameplayPhase { get; private set; } = LevelPhase.Playing;
        public int LevelNumber => m_LevelNumber;

        public LevelStateMachine()
        {
            m_Machine = new StateMachine();
            // He.Core.StateMachine keys StateNodes by CLR Type, so each LevelPhase needs its own state class.
            m_States = new PhaseState[]
            {
                new IntroCutsceneState(),
                new PlayingState(),
                new FrenzyState(),
                new PausedState(),
                new ResultState()
            };

            m_Machine.OnStateChanged += HandleStateChanged;
            m_Machine.SetState(m_States[(int)LevelPhase.Result]);
        }

        public void SetPhase(LevelPhase nextPhase, int levelNumber, bool forceReenter = false)
        {
            m_LevelNumber = levelNumber;
            PhaseState target = m_States[(int)nextPhase];

            if (forceReenter)
            {
                m_Machine.SetState(target);
            }
            else
            {
                m_Machine.ChangeState(target);
            }
        }

        public void Update(float deltaTime)
        {
            m_Machine.Update(deltaTime);
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            m_Machine.FixedUpdate(fixedDeltaTime);
        }

        private void HandleStateChanged(IState previousState, IState nextState)
        {
            LevelPhase prev = previousState is PhaseState prevPhase ? prevPhase.Phase : CurrentPhase;
            LevelPhase next = nextState is PhaseState nextPhase ? nextPhase.Phase : LevelPhase.Result;

            PreviousPhase = prev;
            CurrentPhase = next;

            if (next == LevelPhase.Playing || next == LevelPhase.Frenzy)
            {
                LastActiveGameplayPhase = next;
            }

            EventBus<LevelPhaseChangedEvent>.Raise(new LevelPhaseChangedEvent(prev, next, m_LevelNumber));
        }
    }
}
