using System;
using System.Collections.Generic;

namespace He.Core.StateMachines
{
    /// <summary>
    /// Zero-GC finite state machine supporting directed transitions and global "Any" transitions.
    /// Evaluates transitions strictly with indexed <c>for</c> loops for zero per-frame allocations.
    /// </summary>
    public sealed class StateMachine
    {
        private readonly Dictionary<Type, StateNode> m_Nodes = new(8);
        private readonly List<ITransition> m_AnyTransitions = new(4);
        private StateNode m_Current;

        public IState CurrentState => m_Current?.State;

        /// <summary>
        /// Invoked whenever the active state changes: (previousState, nextState).
        /// </summary>
        public event Action<IState, IState> OnStateChanged;

        public void Update(float deltaTime)
        {
            ITransition transition = GetTransition();
            if (transition != null)
            {
                ChangeState(transition.To);
            }

            m_Current?.State.OnUpdate(deltaTime);
        }

        public void FixedUpdate(float fixedDeltaTime)
        {
            m_Current?.State.OnFixedUpdate(fixedDeltaTime);
        }

        public void SetState(IState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            IState previous = m_Current?.State;
            m_Current?.State.OnExit();
            m_Current = GetOrAddNode(state);
            m_Current.State.OnEnter();
            OnStateChanged?.Invoke(previous, m_Current.State);
        }

        public void ChangeState(IState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (m_Current != null && ReferenceEquals(state, m_Current.State))
            {
                return;
            }

            IState previous = m_Current?.State;
            m_Current?.State.OnExit();
            m_Current = GetOrAddNode(state);
            m_Current.State.OnEnter();
            OnStateChanged?.Invoke(previous, m_Current.State);
        }

        public void AddTransition(IState from, IState to, IPredicate condition)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }

            StateNode fromNode = GetOrAddNode(from);
            StateNode toNode = GetOrAddNode(to);
            fromNode.AddTransition(toNode.State, condition);
        }

        public void AddTransition(IState from, IState to, Func<bool> condition)
        {
            AddTransition(from, to, new FuncPredicate(condition));
        }

        public void AddAnyTransition(IState to, IPredicate condition)
        {
            StateNode toNode = GetOrAddNode(to);
            m_AnyTransitions.Add(new Transition(toNode.State, condition));
        }

        public void AddAnyTransition(IState to, Func<bool> condition)
        {
            AddAnyTransition(to, new FuncPredicate(condition));
        }

        private ITransition GetTransition()
        {
            for (int i = 0; i < m_AnyTransitions.Count; i++)
            {
                ITransition anyTransition = m_AnyTransitions[i];
                if ((m_Current == null || !ReferenceEquals(anyTransition.To, m_Current.State)) &&
                    anyTransition.Condition.Evaluate())
                {
                    return anyTransition;
                }
            }

            if (m_Current != null)
            {
                List<ITransition> transitions = m_Current.Transitions;
                for (int i = 0; i < transitions.Count; i++)
                {
                    ITransition transition = transitions[i];
                    if (transition.Condition.Evaluate())
                    {
                        return transition;
                    }
                }
            }

            return null;
        }

        private StateNode GetOrAddNode(IState state)
        {
            Type type = state.GetType();
            if (!m_Nodes.TryGetValue(type, out StateNode node))
            {
                node = new StateNode(state);
                m_Nodes.Add(type, node);
            }

            return node;
        }

        private sealed class StateNode
        {
            public IState State { get; }
            public List<ITransition> Transitions { get; }

            public StateNode(IState state)
            {
                State = state;
                Transitions = new List<ITransition>(4);
            }

            public void AddTransition(IState to, IPredicate condition)
            {
                Transitions.Add(new Transition(to, condition));
            }
        }
    }
}
