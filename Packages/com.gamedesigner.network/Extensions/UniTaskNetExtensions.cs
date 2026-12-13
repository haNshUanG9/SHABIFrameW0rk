using System;
using System.Threading;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Net.Share;
using Net.System;
using Net.Helper;

namespace Cysharp.Threading.Tasks
{
    public class UniTaskNetExtensions
    {
        [StructLayout(LayoutKind.Sequential)]
        public readonly struct EventAwaitable<T>
        {
            private readonly TimerSchedule schedule;
            private readonly long time;
            private readonly Func<T, bool> update;
            private readonly T state;

            [StructLayout(LayoutKind.Sequential)]
            public readonly struct Awaiter : ICriticalNotifyCompletion, INotifyCompletion
            {
                private readonly EventAwaitable<T> awaitable;
                public bool IsCompleted => false;

                public Awaiter(in EventAwaitable<T> awaitable)
                {
                    this.awaitable = awaitable;
                }

                public void GetResult()
                {
                }

                public void OnCompleted(Action continuation)
                {
                    UnsafeOnCompleted(continuation);
                }

                public void UnsafeOnCompleted(Action continuation)
                {
                    awaitable.schedule.AddSchedule(0f, Run, continuation);
                }

                private bool Run(Action state)
                {
                    if (awaitable.schedule.ElapsedTime < awaitable.time)
                        if (!awaitable.update(awaitable.state))
                            return true;
                    state();
                    return false;
                }
            }

            public EventAwaitable(TimerSchedule schedule, int time, Func<T, bool> update, T state)
            {
                this.schedule = schedule;
                this.time = schedule.ElapsedTime + time;
                this.update = update;
                this.state = state;
            }

            public Awaiter GetAwaiter()
            {
                return new Awaiter(this);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public readonly struct CallbackAwaitable
        {
            private readonly TimerSchedule schedule;
            private readonly long time;
            private readonly RpcModelAsync state;

            [StructLayout(LayoutKind.Sequential)]
            public readonly struct Awaiter : ICriticalNotifyCompletion, INotifyCompletion
            {
                private readonly CallbackAwaitable awaitable;
                public bool IsCompleted => false;

                public Awaiter(in CallbackAwaitable awaitable)
                {
                    this.awaitable = awaitable;
                }

                public void GetResult()
                {
                }

                public void OnCompleted(Action continuation)
                {
                    UnsafeOnCompleted(continuation);
                }

                public void UnsafeOnCompleted(Action continuation)
                {
                    awaitable.state.callback = continuation;
                    awaitable.schedule.AddSchedule(0f, Run);
                }

                private bool Run()
                {
                    if (awaitable.schedule.ElapsedTime < awaitable.time)
                        if (!awaitable.state.IsCompleted)
                            return true;
                    var original = Interlocked.Exchange(ref awaitable.state.callback, null);
                    original?.Invoke();
                    return false;
                }
            }

            public CallbackAwaitable(TimerSchedule schedule, int time, RpcModelAsync state)
            {
                this.schedule = schedule;
                this.time = schedule.ElapsedTime + time;
                this.state = state;
            }

            public Awaiter GetAwaiter()
            {
                return new Awaiter(this);
            }
        }

        public struct SwitchToMainThreadAwaitable
        {
            readonly JobQueueHelper queue;

            public SwitchToMainThreadAwaitable(JobQueueHelper queue)
            {
                this.queue = queue;
            }

            public Awaiter GetAwaiter() => new Awaiter(queue);

            public struct Awaiter : ICriticalNotifyCompletion
            {
                readonly JobQueueHelper queue;

                public Awaiter(JobQueueHelper queue)
                {
                    this.queue = queue;
                }

                public bool IsCompleted
                {
#if !SERVICE
                    get => PlayerLoopHelper.MainThreadId == Thread.CurrentThread.ManagedThreadId;
#else
                    get => false;
#endif
                }

                public void GetResult() { }

                public void OnCompleted(Action continuation)
                {
                    UnsafeOnCompleted(continuation);
                }

                public void UnsafeOnCompleted(Action continuation)
                {
                    queue.Call(continuation);
                }
            }
        }

        public struct SwitchToNetThreadPoolAwaitable
        {
            public Awaiter GetAwaiter() => new();

            public struct Awaiter : ICriticalNotifyCompletion
            {
                public bool IsCompleted
                {
#if !SERVICE
                    get => PlayerLoopHelper.MainThreadId == Thread.CurrentThread.ManagedThreadId;
#else
                    get => false;
#endif
                }

                public void GetResult() { }

                public void OnCompleted(Action continuation)
                {
                    UnsafeOnCompleted(continuation);
                }

                public void UnsafeOnCompleted(Action continuation)
                {
                    Net.System.ThreadPool.UnsafeQueueUserWorkItem(continuation);
                }
            }
        }

        public static EventAwaitable<T> Wait<T>(int time, Func<T, bool> update, T state) => Wait(TimerManager.Schedule, time, update, state);

        public static EventAwaitable<T> Wait<T>(TimerSchedule schedule, int time, Func<T, bool> update, T state)
        {
            return new EventAwaitable<T>(schedule, time, update, state);
        }

        public static CallbackAwaitable WaitCallback(TimerSchedule schedule, int time, RpcModelAsync modelTask)
        {
            return new CallbackAwaitable(schedule, time, modelTask);
        }

        public static SwitchToMainThreadAwaitable SwitchToMainThread(JobQueueHelper queue)
        {
            return new SwitchToMainThreadAwaitable(queue);
        }

        public static SwitchToNetThreadPoolAwaitable SwitchToNetThreadPool()
        {
            return new SwitchToNetThreadPoolAwaitable();
        }
    }
}
