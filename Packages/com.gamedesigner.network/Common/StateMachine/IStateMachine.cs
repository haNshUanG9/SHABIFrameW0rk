namespace Net.Common
{
    /// <summary>状态切换选项（可组合）</summary>
    [global::System.Flags]
    public enum StateChangeFlags
    {
        /// <summary>
        /// 默认：非强制切换，切换成功时触发新状态的 OnEnter。
        /// 目标状态与当前状态相同时什么也不做（ILoopState 则重放 OnLoopExit → OnLoopEnter）。
        /// </summary>
        None = 0,

        /// <summary>强制切换：即使目标状态就是当前状态，也照常走一遍 OnExit → OnEnter</summary>
        Force = 1 << 0,

        /// <summary>切换时不触发新状态的 OnEnter（只改状态下标，适合状态自己已经初始化好的场合）</summary>
        SkipEnter = 1 << 1,
    }

    public interface IStateMachine
    {
        int StateIndex { get; }
        /// <summary>上一个状态的下标（一次都没切过状态时为 -1）</summary>
        int PrevStateIndex { get; }
        /// <summary>上一个状态对象（一次都没切过状态时为 null）</summary>
        IState PrevState { get; }
        void AddState(IState state, params object[] args);
        void RemoveState(IState state);
        void ClearStates();
        void ChangeState(int stateIndex, StateChangeFlags flags = StateChangeFlags.None, params object[] args);
        void Update();
    }

    public interface IStateMachine<T> : IStateMachine
    {
        T Self { get; set; }
    }
}