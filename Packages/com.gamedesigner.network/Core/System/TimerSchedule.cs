using System;
using System.Threading;
#if !UNITY_WEBGL
using Cysharp.Threading.Tasks;
#endif

namespace Net.System
{
    /// <summary>
    /// 计时器调度类
    /// </summary>
    public class TimerSchedule
    {
        public abstract class TimerAction : IDisposable
        {
            public string name;
            public long triggerTime;      // 触发时间（毫秒，基于ElapsedTime）
            public int invokeCount;       // 调用次数，-1为无限循环
            public long interval;         // 间隔时间（毫秒）
            public int scheduleId;
            public bool IsAsync;
            public bool IsCompleted;
            public TimerSchedule Timer;
            internal bool isRemoved;

            public void SetIntervalTime(long value)
            {
                interval = value;
            }

            public abstract void Update(long elapsedTime);

            protected void TryComplete(long elapsedTime)
            {
                if (elapsedTime < triggerTime)
                    return;
#if !UNITY_WEBGL
                if (IsAsync)
                {
                    if (!IsCompleted)
                        return;
                    IsCompleted = false;
                    ThreadPool.UnsafeQueueUserWorkItem(_ => OnComplete(), null);
                    return;
                }
#endif
                OnComplete();
            }

            protected abstract void OnComplete();
            public abstract void Dispose();

            public override string ToString()
            {
                return $"{name}";
            }
        }

        public class SimpleTimer : TimerAction
        {
            public Action onComplete;
            public Action onTick;

            public override void Update(long elapsedTime)
            {
                onTick?.Invoke();
                TryComplete(elapsedTime);
            }

            protected override void OnComplete()
            {
                try
                {
                    onComplete();
                }
                catch (Exception ex)
                {
                    NDebug.LogError(ex);
                }
                if (invokeCount == -1)
                    triggerTime = Timer.ElapsedTime + interval;
                else if (--invokeCount <= 0)
                    isRemoved = true;
                IsCompleted = true;
            }

            public override void Dispose()
            {
                onComplete = null;
                onTick = null;
            }
        }

        public abstract class TimerAction<T> : TimerAction
        {
            public T data;
        }

        public class SimpleTimer<T> : TimerAction<T>
        {
            public Action<T> onComplete;
            public Action<T> onTick;

            public override void Update(long elapsedTime)
            {
                onTick?.Invoke(data);
                TryComplete(elapsedTime);
            }

            protected override void OnComplete()
            {
                try
                {
                    onComplete(data);
                }
                catch (Exception ex)
                {
                    NDebug.LogError(ex);
                }
                if (invokeCount == -1)
                    triggerTime = Timer.ElapsedTime + interval;
                else if (--invokeCount <= 0)
                    isRemoved = true;
                IsCompleted = true;
            }

            public override void Dispose()
            {
                onComplete = null;
                onTick = null;
            }
        }

        public class ConditionalTimer : TimerAction
        {
            public Func<bool> onComplete;
            public Action onTick;

            public override void Update(long elapsedTime)
            {
                onTick?.Invoke();
                TryComplete(elapsedTime);
            }

            protected override void OnComplete()
            {
                try
                {
                    if (onComplete())
                        triggerTime = Timer.ElapsedTime + interval;
                    else
                        isRemoved = true;
                }
                catch (Exception ex)
                {
                    NDebug.LogError(ex);
                }
                finally
                {
                    IsCompleted = true;
                }
            }

            public override void Dispose()
            {
                onComplete = null;
                onTick = null;
            }
        }

        public class AsyncConditionalTimer : TimerAction
        {
            public Func<UniTask<bool>> onComplete;
            public Action onTick;

            public override void Update(long elapsedTime)
            {
                onTick?.Invoke();
                TryComplete(elapsedTime);
            }

            protected override async void OnComplete()
            {
                try
                {
                    if (await onComplete())
                        triggerTime = Timer.ElapsedTime + interval;
                    else
                        isRemoved = true;
                }
                catch (Exception ex)
                {
                    NDebug.LogError(ex);
                }
                finally
                {
                    IsCompleted = true;
                }
            }

            public override void Dispose()
            {
                onComplete = null;
                onTick = null;
            }
        }

        public class ConditionalTimer<T> : TimerAction<T>
        {
            public Func<T, bool> onComplete;
            public Action<T> onTick;

            public override void Update(long elapsedTime)
            {
                onTick?.Invoke(data);
                TryComplete(elapsedTime);
            }

            protected override void OnComplete()
            {
                try
                {
                    if (onComplete(data))
                        triggerTime = Timer.ElapsedTime + interval;
                    else
                        isRemoved = true;
                }
                catch (Exception ex)
                {
                    NDebug.LogError(ex);
                }
                finally
                {
                    IsCompleted = true;
                }
            }

            public override void Dispose()
            {
                onComplete = null;
                onTick = null;
            }
        }

        public readonly FastListSafe<TimerAction> schedules = new();
        private readonly TimerTick timerTick = new();
        private int nextScheduleId = 1000;

        /// <summary>
        /// 获取真实流逝时间（毫秒）
        /// </summary>
        public long ElapsedTime => timerTick.ElapsedTime;

        /// <summary>
        /// 获取上一帧的实际增量时间（秒）
        /// </summary>
        public float DeltaTime => timerTick.DeltaTime;

        /// <summary>
        /// 获取当前时间（秒）
        /// </summary>
        public float Time => timerTick.Time;

        /// <summary>
        /// 添加计时器调度, timeSeconds时间后调用onComplete
        /// </summary>
        public int AddSchedule(float timeSeconds, Action onComplete, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), null, onComplete, isAsync);

        public int AddSchedule(float timeSeconds, Action onTick, Action onComplete, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), onTick, onComplete, isAsync);

        /// <summary>
        /// 添加重置计时器调度
        /// </summary>
        public void AddResetSchedule(string nameKey, float timeSeconds, Action onComplete, int restartMode = 0, bool isAsync = false)
        {
            var schedule = GetSchedule(nameKey);
            if (schedule == null)
                AddSchedule(nameKey, (long)(timeSeconds * 1000f), null, onComplete, isAsync);
            else
                ResetTimeInterval(schedule.scheduleId, (long)(timeSeconds * 1000f), restartMode);
        }

        /// <summary>
        /// 添加计时器调度, timeSeconds时间后调用onComplete
        /// </summary>
        public int AddSchedule<T>(float timeSeconds, Action<T> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), 0, null, onComplete, obj, isAsync);

        public int AddSchedule<T>(float timeSeconds, Action<T> onTick, Action<T> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), 0, onTick, onComplete, obj, isAsync);

        /// <summary>
        /// 添加计时器调度, 当timeSeconds时间到调用onComplete, 总共调用invokeCount次数
        /// </summary>
        public int AddSchedule<T>(float timeSeconds, int invokeCount, Action<T> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), invokeCount, null, onComplete, obj, isAsync);

        public int AddSchedule<T>(float timeSeconds, int invokeCount, Action<T> onTick, Action<T> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), invokeCount, onTick, onComplete, obj, isAsync);

        /// <summary>
        /// 添加计时器调度, 当timeSeconds时间到调用onComplete, 当onComplete返回true则timeSeconds时间后再次调用
        /// </summary>
        public int AddSchedule(float timeSeconds, Func<bool> onComplete, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), null, onComplete, isAsync);

        public int AddSchedule(float timeSeconds, Action onTick, Func<bool> onComplete, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), onTick, onComplete, isAsync);

        /// <summary>
        /// 添加计时器调度, 当timeSeconds时间到调用onComplete, 当onComplete返回true则timeSeconds时间后再次调用
        /// </summary>
        public int AddSchedule(string name, float timeSeconds, Func<bool> onComplete, bool isAsync = false) => AddSchedule(name, (long)(timeSeconds * 1000f), null, onComplete, isAsync);

        public int AddSchedule(string name, float timeSeconds, Action onTick, Func<bool> onComplete, bool isAsync = false) => AddSchedule(name, (long)(timeSeconds * 1000f), onTick, onComplete, isAsync);

        /// <summary>
        /// 添加计时器调度, 当intervalMs时间到调用onComplete, 当onComplete返回true则intervalMs时间后再次调用
        /// </summary>
        public int AddSchedule(string name, long intervalMs, Func<bool> onComplete, bool isAsync = false) => AddSchedule(name, intervalMs, null, onComplete, isAsync);

        /// <summary>
        /// 添加计时调度, 当timeSeconds时间到调用onComplete, 当onComplete返回true则timeSeconds时间后再次调用
        /// </summary>
        public int AddSchedule<T>(float timeSeconds, Func<T, bool> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), null, onComplete, obj, isAsync);

        public int AddSchedule<T>(float timeSeconds, Action<T> onTick, Func<T, bool> onComplete, T obj, bool isAsync = false) => AddSchedule(string.Empty, (long)(timeSeconds * 1000f), onTick, onComplete, obj, isAsync);

        public int AddSchedule(string name, long intervalMs, Action onTick, Action onComplete, bool isAsync = false)
        {
            var scheduleID = Interlocked.Increment(ref nextScheduleId);
            var scheduleObj = new SimpleTimer()
            {
                name = name,
                triggerTime = ElapsedTime + intervalMs,
                scheduleId = scheduleID,
                interval = intervalMs,
                IsAsync = isAsync,
                onComplete = onComplete,
                onTick = onTick,
                IsCompleted = true,
                Timer = this,
            };
            schedules.Add(scheduleObj);
            return scheduleID;
        }

        public int AddSchedule<T>(string name, long intervalMs, int invokeCount, Action<T> onTick, Action<T> onComplete, T obj, bool isAsync = false)
        {
            var scheduleID = Interlocked.Increment(ref nextScheduleId);
            var scheduleObj = new SimpleTimer<T>()
            {
                name = name,
                triggerTime = ElapsedTime + intervalMs,
                scheduleId = scheduleID,
                interval = intervalMs,
                data = obj,
                invokeCount = invokeCount,
                IsAsync = isAsync,
                onComplete = onComplete,
                onTick = onTick,
                IsCompleted = true,
                Timer = this,
            };
            schedules.Add(scheduleObj);
            return scheduleID;
        }

        public int AddSchedule<T>(string name, long intervalMs, Action<T> onTick, Func<T, bool> onComplete, T obj, bool isAsync = false)
        {
            var scheduleID = Interlocked.Increment(ref nextScheduleId);
            var scheduleObj = new ConditionalTimer<T>()
            {
                name = name,
                triggerTime = ElapsedTime + intervalMs,
                scheduleId = scheduleID,
                interval = intervalMs,
                data = obj,
                IsAsync = isAsync,
                onComplete = onComplete,
                onTick = onTick,
                IsCompleted = true,
                Timer = this,
            };
            schedules.Add(scheduleObj);
            return scheduleID;
        }

        /// <summary>
        /// 添加计时器调度, 当intervalMs时间到调用onComplete, 当onComplete返回true则重复, 返回false则移除
        /// </summary>
        public int AddSchedule(string name, long intervalMs, Action onTick, Func<bool> onComplete, bool isAsync = false)
        {
            var scheduleID = Interlocked.Increment(ref nextScheduleId);
            var scheduleObj = new ConditionalTimer()
            {
                name = name,
                triggerTime = ElapsedTime + intervalMs,
                scheduleId = scheduleID,
                interval = intervalMs,
                IsAsync = isAsync,
                onComplete = onComplete,
                onTick = onTick,
                IsCompleted = true,
                Timer = this,
            };
            schedules.Add(scheduleObj);
            return scheduleID;
        }

        /// <summary>
        /// 添加异步条件计时器调度
        /// </summary>
        public int AddSchedule(string name, long intervalMs, Action onTick, Func<UniTask<bool>> onComplete, bool isAsync = true)
        {
            var scheduleID = Interlocked.Increment(ref nextScheduleId);
            var scheduleObj = new AsyncConditionalTimer()
            {
                name = name,
                triggerTime = ElapsedTime + intervalMs,
                scheduleId = scheduleID,
                interval = intervalMs,
                IsAsync = isAsync,
                onComplete = onComplete,
                onTick = onTick,
                IsCompleted = true,
                Timer = this,
            };
            schedules.Add(scheduleObj);
            return scheduleID;
        }

        public void FixedUpdate(long interval = 16, bool sleep = false)//60帧
        {
            FixedUpdate(PreciseClock.Milliseconds, interval, sleep);
        }

        public void FixedUpdate(long currentTick, long interval, bool sleep = false)//60帧
        {
            if (timerTick.CheckTimeout(currentTick, interval, sleep))
            {
                UpdateLogic();
            }
        }

        public void Update(long interval = 16)//60帧
        {
            timerTick.ElapsedTime += interval;
            UpdateLogic();
        }

        public void UpdateLogic()
        {
            var elapsedTime = ElapsedTime;
            var count = schedules.Count;
            for (int i = 0; i < count; i++)
            {
                var schedule = schedules.Items[i];
                if (schedule == null)
                    continue;
                if (schedule.isRemoved)
                {
                    schedule.Dispose();
                    schedules.RemoveAt(i);
                    count = schedules.Count;
                    if (i >= 0) i--;
                    continue;
                }
                schedule.Update(elapsedTime);
            }
        }

        /// <summary>
        /// 获取计时调度
        /// </summary>
        /// <param name="scheduleId"></param>
        public TimerAction GetSchedule(int scheduleId)
        {
            for (int i = 0; i < schedules.Count; i++)
            {
                var schedule = schedules[i];
                if (schedule == null)
                    continue;
                if (schedule.scheduleId == scheduleId)
                {
                    return schedule;
                }
            }
            return null;
        }

        public TimerAction GetSchedule(string name)
        {
            for (int i = 0; i < schedules.Count; i++)
            {
                var schedule = schedules[i];
                if (schedule == null)
                    continue;
                if (schedule.name == name)
                {
                    return schedule;
                }
            }
            return null;
        }

        /// <summary>
        /// 移除调度
        /// </summary>
        /// <param name="scheduleId"></param>
        /// <returns>是否找到并移除。</returns>
        public bool RemoveSchedule(int scheduleId)
        {
            for (int i = 0; i < schedules.Count; i++)
            {
                var schedule = schedules[i];
                if (schedule == null)
                    continue;
                if (schedule.scheduleId == scheduleId)
                {
                    schedule.isRemoved = true;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 重置计时器调度间隔
        /// </summary>
        /// <param name="scheduleID"></param>
        /// <param name="interval"></param>
        /// <param name="restartMode">1: 是否废弃之前的计时, 从当前重新开始新的计时 2: 使时间到达</param>
        public void ResetTimeInterval(int scheduleID, long interval, int restartMode = 0)
        {
            var schedule = GetSchedule(scheduleID);
            if (schedule != null)
            {
                if (restartMode == 1)
                    schedule.triggerTime = ElapsedTime + interval;
                else if (restartMode == 2)
                    schedule.triggerTime = 0;
                schedule.interval = interval;
            }
        }

        /// <summary>
        /// 重置调度
        /// </summary>
        public void ResetSchedules()
        {
            for (int i = 0; i < schedules.Count; i++)
            {
                var schedule = schedules[i];
                if (schedule == null)
                    continue;
                schedule.IsCompleted = true;
            }
        }

        /// <summary>
        /// 清除调度列表
        /// </summary>
        public void Clear()
        {
            schedules.Clear();
        }
    }

    /// <summary>
    /// 计时器tick信息
    /// </summary>
    public class TimerTick
    {
        private uint frameCount;
        private uint prevFrameCount;    // 上一帧的帧计数
        private long startTick;         // 前一秒的tick
        private long nextTick;
        private long prevTick;          // 上一帧的tick
        private long elapsedTime;       // 真实流逝时间（毫秒）
        private float deltaTimeSec;     // 上一帧的增量时间（秒）
        private long maximumDeltaTime = 333;

        /// <summary>
        /// 获取真实流逝时间（毫秒）
        /// </summary>
        public long ElapsedTime { get => elapsedTime; internal set => elapsedTime = value; }

        /// <summary>
        /// 获取上一帧的增量时间（秒）
        /// </summary>
        public float DeltaTime => deltaTimeSec;

        /// <summary>
        /// 获取当前时间（秒）
        /// </summary>
        public float Time => elapsedTime / 1000f;

        /// <summary>
        /// 获取当前帧率
        /// </summary>
        public uint FPS => prevFrameCount;

        /// <summary>
        /// 获取最大允许的deltaTime（秒）
        /// </summary>
        public float MaximumDeltaTime { get => maximumDeltaTime / 1000f; set => maximumDeltaTime = (long)(value * 1000f); }

        public TimerTick()
        {
            frameCount = 0;
            prevTick = PreciseClock.Milliseconds;
            startTick = prevTick;
            nextTick = startTick + 1000L;
            elapsedTime = 0;
            deltaTimeSec = 0f;
        }

        /// <summary>
        /// 检测时间是否到达
        /// <para>
        /// currentTick 使用单调递增的 long 毫秒(PreciseClock.Milliseconds), 因此不再存在 uint 回绕问题,
        /// 无需再靠 uint.MaxValue / "差值大于2000" 之类的补丁猜测回绕。
        /// </para>
        /// </summary>
        /// <param name="currentTick"></param>
        /// <param name="interval">间隔最大是1000</param>
        /// <param name="sleep"></param>
        /// <returns></returns>
        public bool CheckTimeout(long currentTick, long interval, bool sleep = false) //60帧
        {
            var frameRate = 1000L / interval;
            if (currentTick >= nextTick)
            {
                prevFrameCount = frameCount;
                frameCount = 0u;
                startTick = currentTick;
                nextTick = currentTick + 1000L;
                return false; //这里返回true会调用两次
            }
            else if (frameCount <= frameRate && (currentTick - startTick) >= frameCount * interval)
            {
                frameCount++;
                long clampedDeltaMs = Math.Min(currentTick - prevTick, maximumDeltaTime);
                deltaTimeSec = clampedDeltaMs / 1000f;
                elapsedTime += clampedDeltaMs;
                prevTick = currentTick;
                return true;
            }
            else
            {
                if (sleep) Thread.Sleep(1);
            }
            return false;
        }
    }

    /// <summary>
    /// 高精度时钟
    /// <para>
    /// 替代 Environment.TickCount。后者的分辨率受系统时钟节拍限制(Windows 默认为 15.6ms),
    /// 会让 TimerTick.CheckTimeout 里的 delta 只能按 15.6ms 的台阶往上跳,
    /// 于是 interval 型调度(例如场景 Update 的 16ms)会被量化台阶二次拖慢,
    /// 实测 16ms 的间隔只跑到 40 次/秒。
    /// </para>
    /// <para>
    /// Stopwatch 基于 QueryPerformanceCounter, 精度远高于 1ms, 可让 delta 反映真实流逝时间。
    /// 且返回值是单调递增的 long 毫秒, 不会像 uint 那样约 49.7 天回绕一次。
    /// </para>
    /// <para>
    /// 若需回退到系统时钟, 请使用 Environment.TickCount64(long) 而不是 TickCount(int)。
    /// </para>
    /// </summary>
    public static class PreciseClock
    {
        private static readonly global::System.Diagnostics.Stopwatch stopwatch = global::System.Diagnostics.Stopwatch.StartNew();

        /// <summary>
        /// 毫秒(long, 单调递增, 不截断), 作为全框架统一的 tick 时间源
        /// </summary>
        public static long Milliseconds => stopwatch.ElapsedMilliseconds;
    }
}