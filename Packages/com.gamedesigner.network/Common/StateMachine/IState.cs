namespace Net.Common
{
    public interface IState
    {
        IStateMachine Machine { get; set; }

        void Initialize(params object[] args);

        void OnEnter(params object[] args);
        void OnUpdate();
        void OnExit();
    }

    public interface ILoopState : IState
    {
        void OnLoopEnter(params object[] args);
        void OnLoopExit();
    }

    public interface IState<T> : IState
    {
        T Self { get; }
    }
}