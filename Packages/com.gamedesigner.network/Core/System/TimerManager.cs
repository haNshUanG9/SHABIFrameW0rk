using System;
using System.Threading;
#if UNITY_5_3_OR_NEWER
using UnityEngine.LowLevel;
#endif
using System.Collections.Generic;

namespace Net.System
{
    /// <summary>
    /// 计时器管理器, 负责执行计时器事件
    /// </summary>
    public class TimerManager
    {
#if !UNITY_WEBGL
        private static Thread EventThread;
#endif
        /// <summary>
        /// 计时器对象
        /// </summary>
        public static TimerSchedule Schedule { get; private set; } = new();
        /// <summary>
        /// 时间计数间隔
        /// </summary>
        public static long Interval { get; set; } = 1;
        /// <summary>
        /// 运行中?
        /// </summary>
        public static bool IsRuning { get; set; }
#if UNITY_EDITOR
        public static Action OnStop { get; set; } //重新播放游戏不reload时处理, 当不reload时, 退出游戏静态实例还是会存在, 所以需要自己释放
#endif

#if SERVICE
        static TimerManager()
        {
            Init();
            Start();
        }
#endif

        private static void Init()
        {
            IsRuning = true;
        }

#if UNITY_EDITOR
        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            switch (state)
            {
                case UnityEditor.PlayModeStateChange.EnteredPlayMode:
                    IsRuning = true;
                    break;
                case UnityEditor.PlayModeStateChange.ExitingPlayMode:
                    IsRuning = false;
                    OnStop?.Invoke();
                    ThreadPool.Stop();
                    break;
            }
        }
#endif

#if UNITY_5_3_OR_NEWER
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
#endif
        private static void Initialize()
        {
#if UNITY_EDITOR && !UNITY_WEBGL
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged; //使用不重新加载domain时需要处理
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EventThread = null;
            OnStop = null;
#endif
#if UNITY_5_3_OR_NEWER // Unity的PlayerLoop注入，服务端不编译
#if !UNITY_WEBGL //在webgl平台下 必须是主线程
            if (Config.Config.MainThreadTick)
#endif
            {
                var playerLoop = PlayerLoop.GetCurrentPlayerLoop();
                var runner = new PlayerLoopRunner();
                var runnerLoop = new PlayerLoopSystem
                {
                    type = typeof(PlayerLoopRunner),
                    updateDelegate = runner.Run
                };
                var copyList = new List<PlayerLoopSystem>(playerLoop.subSystemList)
                {
                    runnerLoop
                };
                playerLoop.subSystemList = copyList.ToArray();
                PlayerLoop.SetPlayerLoop(playerLoop);
            }
#endif

            //解决优化模式每次运行不会重新加载程序集调用静态构造函数导致的问题
            Init();
            Start();
        }

        private static void Start()
        {
#if !UNITY_WEBGL
            if (!Config.Config.MainThreadTick)
            {
                Stop(); //unity出现两个事件线程的问题
                EventThread = new Thread(Execute)
                {
                    Name = "EventThread",
                    IsBackground = true
                };
                EventThread.Start();
            }
#endif
        }

        /// <summary>
        /// update每帧调用
        /// </summary>
        public static void Run(long interval)
        {
            Stop();
            Schedule.FixedUpdate(interval, false);
        }

        /// <summary>
        /// 停止计时器线程
        /// </summary>
        public static void Stop()
        {
#if !UNITY_WEBGL
            if (EventThread != null)
            {
                IsRuning = false;
                EventThread.Interrupt();
                EventThread = null;
                Schedule.ResetSchedules(); //当线程直接结束, 也会中断当前异步执行的代码, 导致没有设置完成字段为true问题
            }
#endif
        }

        private static void Execute()
        {
            while (IsRuning)
            {
                try
                {
                    Schedule.FixedUpdate(Interval, true);
                }
                catch (Exception ex)
                {
                    NDebug.LogError("计时器事件异常:" + ex);
                }
            }
        }
    }
}