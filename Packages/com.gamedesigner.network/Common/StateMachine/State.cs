#if ENABLE_SFLOAT
using TFloat = SoftFloat.sfloat;
#else
using TFloat = System.Single;
#endif

namespace Net.Common
{
    public class State<T> : IState<T>
    {
        public T Self => (Machine as IStateMachine<T>).Self;
        public IStateMachine Machine { get; set; }

        public virtual void Initialize(params object[] args)
        {
        }

        public virtual void OnEnter(params object[] args)
        {
        }

        public virtual void OnExit()
        {
        }

        public virtual void OnUpdate()
        {
        }

        public void ChangeState(int stateIndex, StateChangeFlags flags = StateChangeFlags.None, params object[] args)
        {
            Machine.ChangeState(stateIndex, flags, args);
        }
    }

    public class LoopState<T> : State<T>, ILoopState
    {
        public virtual void OnLoopEnter(params object[] args)
        {
        }

        public virtual void OnLoopExit()
        {
        }

        public virtual void HandleOther() { }
    }

    public abstract class StateTimer<T> : LoopState<T>
    {
        public TFloat timer;
        public TFloat duration;
        public TFloat interval;
        protected bool isTrigger;

        public override void OnEnter(params object[] args)
        {
            timer = 0f;
            isTrigger = false;
        }

        public override void OnLoopEnter(params object[] args)
        {
            timer = 0f;
            isTrigger = false;
        }

        public override void OnUpdate()
        {
            timer += DeltaTime();
            if (timer >= (interval * duration) && !isTrigger)
            {
                isTrigger = true;
                OnTrigger();
            }
            HandleOther(); // 其他判断
            if (timer >= duration)
            {
                OnComplete();
            }
        }

        public abstract TFloat DeltaTime();

        public abstract void OnTrigger();

        public abstract void OnComplete();
    }

    public abstract class StateTimerMulti<T> : LoopState<T>
    {
        public TFloat timer;
        public TFloat duration;
        public TFloat[] intervals;

        protected int triggerCount;

        public override void OnEnter(params object[] args)
        {
            timer = 0f;
            triggerCount = -1;
        }

        public override void OnLoopEnter(params object[] args)
        {
            timer = 0f;
            triggerCount = -1;
        }

        public override void OnUpdate()
        {
            timer += DeltaTime();
            for (int i = 0; i < intervals.Length; i++) // 如果速度很快，一帧完成也要触发所有事件
            {
                if (timer >= (duration * intervals[i]) && triggerCount < i)
                {
                    triggerCount++;
                    OnTrigger(triggerCount);
                }
            }
            HandleOther(); // 其他判断
            if (timer >= duration)
            {
                OnComplete();
            }
        }

        public abstract TFloat DeltaTime();

        public abstract void OnTrigger(int triggerCount);

        public abstract void OnComplete();
    }
}