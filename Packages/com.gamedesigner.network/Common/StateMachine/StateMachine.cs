using System.Collections.Generic;

namespace Net.Common
{
    public class StateMachine<T> : IStateMachine<T>
    {
        private readonly List<IState> states = new();
        private int stateIndex = -1; // 要设为-1，第一次ChangeState时会进入第一个状态
        private int prevStateIndex = -1;
        public int StateIndex => stateIndex;
        public int PrevStateIndex => prevStateIndex;
        public IState PrevState => prevStateIndex >= 0 && prevStateIndex < states.Count ? states[prevStateIndex] : null;
        public T Self { get; set; }

        public StateMachine(T self)
        {
            Self = self;
        }

        public void AddState(IState state, params object[] args)
        {
            state.Machine = this;
            state.Initialize(args);
            states.Add(state);
        }

        public void RemoveState(IState state)
        {
            states.Remove(state);
        }

        public void ClearStates()
        {
            states.Clear();
            prevStateIndex = -1;
        }

        public void ChangeState(int stateIndex, StateChangeFlags flags = StateChangeFlags.None, params object[] args)
        {
            if (stateIndex < 0 || stateIndex >= states.Count)
                return;
            if (this.stateIndex == stateIndex && (flags & StateChangeFlags.Force) == 0)
            {
                if (states[this.stateIndex] is ILoopState loopState)
                {
                    loopState.OnLoopExit();
                    loopState.OnLoopEnter(args);
                }
                return;
            }
            if (this.stateIndex != -1)
                states[this.stateIndex].OnExit();
            prevStateIndex = this.stateIndex;
            this.stateIndex = stateIndex;
            if ((flags & StateChangeFlags.SkipEnter) == 0)
                states[this.stateIndex].OnEnter(args);
        }

        public void Update()
        {
            states[stateIndex].OnUpdate();
        }
    }
}