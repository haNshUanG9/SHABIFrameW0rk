using System;
using System.IO;
using System.Text;
#if SERVICE && WINDOWS
using System.Drawing;
using System.Windows.Forms;
#endif
using System.Diagnostics;
using Net.Helper;
using Net.Share;

namespace Net.System
{
    public enum LogType
    {
        Log,
        Warning,
        Error,
    }

    public class LogEntity
    {
        public int count;
        public int row = -1;
        public DateTime time;
        public LogType log;
        public string msg;

        public override string ToString()
        {
            return $"[{time:yyyy-MM-dd HH:mm:ss}][{log}] {msg}";
        }
    }

    /// <summary>
    /// 控制台输出帮助类
    /// </summary>
    public class ConsoleDebug : IDebug
    {
        private readonly FastDictionary<string, LogEntity> dic = new();
        public int count = 1000;
        private int cursorTop;
        private readonly bool collapse;

        public ConsoleDebug(bool collapse)
        {
            this.collapse = collapse;
        }

        public void Output(DateTime time, LogType log, string msg)
        {
            if (collapse)
            {
                if (dic.Count > count)
                {
                    dic.Clear();
                    Console.Clear();
                    cursorTop = 0;
                }
                ref var entity = ref dic.GetValueRefOrAddDefault(log + msg, out var exists);
                if (!exists)
                {
                    entity = new LogEntity
                    {
                        time = time,
                        log = log,
                        msg = msg
                    };
                }
                entity.count++;
                if (entity.row == -1)
                {
                    entity.row = cursorTop;
                    Console.SetCursorPosition(0, cursorTop);
                }
                else
                {
                    Console.SetCursorPosition(0, entity.row);
                }
                var info = $"[{time:yyyy-MM-dd HH:mm:ss}][";
                Console.Write(info);
                Console.ForegroundColor = log == LogType.Log ? ConsoleColor.Green : log == LogType.Warning ? ConsoleColor.Yellow : ConsoleColor.Red;
                info = $"{log}";
                Console.Write(info);
                Console.ResetColor();
                if (entity.count > 1)
                    Console.Write($"] ({entity.count}) {msg}\r\n");
                else
                    Console.Write($"] {msg}\r\n");
                if (Console.CursorTop > cursorTop)
                    cursorTop = Console.CursorTop;
            }
            else
            {
                var info = $"[{time:yyyy-MM-dd HH:mm:ss}][";
                Console.Write(info);
                Console.ForegroundColor = log == LogType.Log ? ConsoleColor.Green : log == LogType.Warning ? ConsoleColor.Yellow : ConsoleColor.Red;
                info = $"{log}";
                Console.Write(info);
                Console.ResetColor();
                Console.Write($"] {msg}\r\n");
            }
        }
    }

#if SERVICE && WINDOWS
    /// <summary>
    /// Form窗口程序输出帮助类
    /// </summary>
    public class FormDebug : IDebug
    {
        private readonly FastDictionary<string, LogEntity> dic = new();
        public int count = 1000;
        public ListBox listBox;
        /// <summary>
        /// 字体颜色
        /// </summary>
        public Brush BackgroundColor;
        /// <summary>
        /// 日志颜色
        /// </summary>
        public Brush LogColor = Brushes.Blue;
        /// <summary>
        /// 警告颜色
        /// </summary>
        public Brush WarningColor = Brushes.Yellow;
        /// <summary>
        /// 错误颜色
        /// </summary>
        public Brush ErrorColor = Brushes.Red;

        public FormDebug(ListBox listBox, Brush backgroundColor = null)
        {
            if (backgroundColor == null)
                backgroundColor = Brushes.Black;
            this.listBox = listBox;
            this.BackgroundColor = backgroundColor;
            listBox.DrawMode = DrawMode.OwnerDrawFixed;
            listBox.DrawItem += DrawItem;
        }

        public void Output(DateTime time, LogType log, string msg)
        {
            if (dic.Count > count)
            {
                dic.Clear();
                listBox.Items.Clear();
            }
            if (!dic.TryGetValue(log + msg, out var entity))
                dic.TryAdd(log + msg, entity = new LogEntity() { time = time, log = log, msg = msg });
            entity.count++;
            if (entity.row == -1)
            {
                entity.row = listBox.Items.Count;
                listBox.Items.Add(entity);
            }
        }

        public void DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index == -1)
                return;
            var entity = listBox.Items[e.Index] as LogEntity;
            e.DrawBackground();
            e.DrawFocusRectangle();
            var y = e.Bounds.Y;
            var msg = $"[{entity.time.ToString("yyyy-MM-dd HH:mm:ss")}][";
            e.Graphics.DrawString(msg, e.Font, BackgroundColor, 0, y);
            var x = msg.Length * 6;
            msg = $"{entity.log}";
            var color = entity.log == LogType.Log ? LogColor : entity.log == LogType.Warning ? WarningColor : ErrorColor;
            e.Graphics.DrawString(msg, e.Font, color, x, y);
            x += msg.Length * 6;
            msg = entity.msg.Split('\r', '\n')[0];
            if (msg.Length >= byte.MaxValue) //文字过多会报异常
                msg = msg.Substring(0, byte.MaxValue);
            if (entity.count > 1)
                e.Graphics.DrawString($"] ({entity.count}) {msg}", e.Font, BackgroundColor, x, y);
            else
                e.Graphics.DrawString($"] {msg}", e.Font, BackgroundColor, x, y);
        }
    }
#endif

    public interface IDebug
    {
        void Output(DateTime time, LogType log, string msg);
    }

    /// <summary>
    /// 写入日志模式
    /// </summary>
    public enum WriteLogMode
    {
        /// <summary>
        /// 啥都不干
        /// </summary>
        None = 0,
        /// <summary>
        /// 写入普通日志
        /// </summary>
        Log,
        /// <summary>
        /// 写入警告日志
        /// </summary>
        Warn,
        /// <summary>
        /// 写入错误日志
        /// </summary>
        Error,
        /// <summary>
        /// 三种日志全部写入
        /// </summary>
        All,
        /// <summary>
        /// 只写入警告日志和错误日志
        /// </summary>
        WarnAndError,
    }

    /// <summary>
    /// 消息输入输出处理类
    /// </summary>
    public static class NDebug
    {
        /// <summary>
        ///  输出日志名称--如果使用
        /// </summary>
        public static string Name { get; set; }
        /// <summary>
        /// 输出调式消息
        /// </summary>
        public static event Action<string> LogHandle;
        /// <summary>
        /// 输出调式错误消息
        /// </summary>
        public static event Action<string> LogErrorHandle;
        /// <summary>
        /// 输出调式警告消息
        /// </summary>
        public static event Action<string> LogWarningHandle;
        /// <summary>
        /// 输出信息处理事件
        /// </summary>
        public static event Action<DateTime, LogType, string> Output;
        /// <summary>
        /// 输出日志最多容纳条数
        /// </summary>
        public static int LogMax { get; set; } = 10000;
        /// <summary>
        /// 输出错误日志最多容纳条数
        /// </summary>
        public static int LogErrorMax { get; set; } = 10000;
        /// <summary>
        /// 输出警告日志最多容纳条数
        /// </summary>
        public static int LogWarningMax { get; set; } = 10000;
        /// <summary>
        /// 每次执行可连续输出多少条日志, 默认输出300 * 3条
        /// </summary>
        public static int LogOutputMax { get; set; } = 300;
        private static readonly QueueSafe<object> logQueue = new();
        private static readonly QueueSafe<object> errorQueue = new();
        private static readonly QueueSafe<object> warningQueue = new();
        /// <summary>
        /// 绑定的输入输出对象
        /// </summary>
        public static IDebug Debug { get; set; }
#if !UNITY_WEBGL
        private static FileStream fileStream;
        private static int writeFileModeID;
        private static bool createLogFile;
#endif
        private static WriteLogMode writeFileMode;
        /// <summary>
        /// 写入日志到文件模式
        /// </summary>
        public static WriteLogMode WriteFileMode
        {
            get => writeFileMode;
            set
            {
                writeFileMode = value;
#if !UNITY_WEBGL
                if (value != WriteLogMode.None)
                {
                    StartCreateTimer();
                    TimerManager.Schedule.RemoveSchedule(writeFileModeID);
                    writeFileModeID = TimerManager.Schedule.AddSchedule("StartCreateTimer", DateTimeHelper.GetNextTime(1, 0, 0, 0), StartCreateTimer); //每0点会创建新的日志文件
                }
#endif
            }
        }

#if !UNITY_WEBGL
        /// <summary>
        /// 启动创建日志文件定时器
        /// </summary>
        public static bool StartCreateTimer()
        {
            createLogFile = true;
            TimerManager.Schedule.ResetTimeInterval(writeFileModeID, DateTimeHelper.GetNextTime(1, 0, 0, 0));
            return true;
        }

        /// <summary>
        /// 停止创建日志文件定时器
        /// </summary>
        public static void StopCreateTimer()
        {
            TimerManager.Schedule.RemoveSchedule(writeFileModeID);
            writeFileModeID = 0;
        }
#endif

#if SERVICE || (UNITY_SERVER && !UNITY_EDITOR)
        static NDebug()
        {
            TimerManager.Schedule.AddSchedule("OutputLog", 0L, OutputLog, true);
            AppDomain.CurrentDomain.UnhandledException += UnhandledExceptionHandler;
        }

        private static void UnhandledExceptionHandler(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception exception)
            {
                var message = new StringBuilder();
                message.AppendLine("程序崩溃信息:");
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                {
                    var memoryStatus = new MEMORYSTATUSEX();
                    memoryStatus.Initialize();
                    Win32KernelAPI.GlobalMemoryStatusEx(ref memoryStatus);
                    message.AppendLine($"内存使用率: {ByteHelper.ToString(memoryStatus.dwMemoryLoad)}%");
                    message.AppendLine($"总物理内存: {ByteHelper.ToString(memoryStatus.ullTotalPhys)}");
                    message.AppendLine($"可用物理内存: {ByteHelper.ToString(memoryStatus.ullAvailPhys)}");
                }
                var currentProcess = Process.GetCurrentProcess();
                var memoryUsed = currentProcess.WorkingSet64;
                message.AppendLine($"当前进程使用的内存: {ByteHelper.ToString(memoryUsed)}");
                message.AppendLine($"异常信息:{exception.Message}");
                message.AppendLine($"错误名称:{exception.Source}");
                message.AppendLine("调用堆栈:");
                message.AppendLine(exception.StackTrace);
                message.AppendLine("如果希望崩溃重启, 可在Main主函数调用Net.Helper.ApplicationHelper.CrashRecovery()注册异常崩溃重启事件!");
                LogError(message.ToString());
                OutputLog();
            }
        }

        private static bool OutputLog()
        {
            try
            {
                var currTime = DateTime.Now;
                CreateLogFile(currTime);
                var logTime = currTime.ToString("yyyy-MM-dd HH:mm:ss");
                var isWrite = writeFileMode == WriteLogMode.All || writeFileMode == WriteLogMode.Log;
                var output = LogOutputMax;
                Log(logQueue, currTime, logTime, output, LogType.Log, LogHandle, isWrite);
                isWrite = writeFileMode == WriteLogMode.All || writeFileMode == WriteLogMode.Warn || writeFileMode == WriteLogMode.WarnAndError;
                output = LogOutputMax;
                Log(warningQueue, currTime, logTime, output, LogType.Warning, LogWarningHandle, isWrite);
                isWrite = writeFileMode == WriteLogMode.All || writeFileMode == WriteLogMode.Error || writeFileMode == WriteLogMode.WarnAndError;
                output = LogOutputMax;
                Log(errorQueue, currTime, logTime, output, LogType.Error, LogErrorHandle, isWrite);
                fileStream?.Flush();
            }
            catch (Exception ex)
            {
                errorQueue.Enqueue(ex.Message);
            }
            return true;
        }

        private static void Log(QueueSafe<object> logQueue, in DateTime currTime, in string logTime, int output, LogType logType, Action<string> logAction, bool isWrite)
        {
            string msg;
            string log;
            while (logQueue.TryDequeue(out object message) && --output > 0)
            {
                if (message == null)
                    continue;
                msg = message.ToString();
                if (logAction != null)
                {
                    log = $"[{logTime}][{logType}] {msg}";
                    logAction(log);
                }
                Output?.Invoke(currTime, logType, msg);
                if (!isWrite)
                    continue;
                log = $"[{logTime}][{logType}] {msg}";
                var bytes = Encoding.UTF8.GetBytes(log + Environment.NewLine);
                fileStream.Write(bytes, 0, bytes.Length);
            }
        }
#endif

#if !UNITY_WEBGL
        public static void CreateLogFile(in DateTime currTime)
        {
            if (createLogFile)
            {
                var path = PathHelper.Combine(Config.Config.BasePath, $"/Log/{currTime.Year}/{currTime.Month:00}/");
                if (!Directory.Exists(path))
                    Directory.CreateDirectory(path);
                path += $"{Name}{currTime:yyyy_MM_dd_HH_mm_ss}{Process.GetCurrentProcess().Id}.txt";
                fileStream?.Close();
                fileStream = new FileStream(path, FileMode.OpenOrCreate);
                var position = fileStream.Length;
                fileStream.Seek(position, SeekOrigin.Begin);
                createLogFile = false;
            }
        }
#endif

        /// <summary>
        /// 输出调式消息
        /// </summary>
        /// <param name="message"></param>
        public static void Log(object message)
        {
            if (logQueue.Count >= LogMax)
                return;
#if SERVICE || (UNITY_SERVER && !UNITY_EDITOR)
            logQueue.Enqueue(message);
#else
            LogHandle?.Invoke($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}][Log] {message}");
            Output?.Invoke(DateTime.Now, LogType.Log, message.ToString());
            if (!TimerManager.IsRuning)
                UnityEngine.Debug.Log(message);
#endif
        }

        /// <summary>
        /// 输出错误消息
        /// </summary>
        /// <param name="message"></param>
        public static void LogError(object message)
        {
            if (errorQueue.Count >= LogErrorMax)
                return;
#if SERVICE || (UNITY_SERVER && !UNITY_EDITOR)
            errorQueue.Enqueue(message);
#else
            LogErrorHandle?.Invoke($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}][Error] {message}");
            Output?.Invoke(DateTime.Now, LogType.Error, message.ToString());
            if (!TimerManager.IsRuning)
                UnityEngine.Debug.LogError(message);
#endif
        }

        /// <summary>
        /// 输出警告消息
        /// </summary>
        /// <param name="message"></param>
        public static void LogWarning(object message)
        {
            if (warningQueue.Count >= LogWarningMax)
                return;
#if SERVICE || (UNITY_SERVER && !UNITY_EDITOR)
            warningQueue.Enqueue(message);
#else
            LogWarningHandle?.Invoke($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}][Warning] {message}");
            Output?.Invoke(DateTime.Now, LogType.Warning, message.ToString());
            if (!TimerManager.IsRuning)
                UnityEngine.Debug.LogWarning(message);
#endif
        }

        /// <summary>
        /// 写入日志文件
        /// </summary>
        /// <param name="message"></param>
        public static void WriteLog(object message)
        {
#if !UNITY_WEBGL
            if (fileStream == null)
                return;
            var bytes = Encoding.UTF8.GetBytes(message.ToString());
            fileStream.Write(bytes, 0, bytes.Length);
            fileStream.Flush();
#endif
        }

        public static void BindLogAll(Action<string> log)
        {
            BindLogAll(log, log, log);
        }

        public static void BindLogAll(Action<string> log, Action<string> warning, Action<string> error)
        {
            if (log != null) LogHandle += log;
            if (warning != null) LogWarningHandle += warning;
            if (error != null) LogErrorHandle += error;
        }

        public static void RemoveLogAll(Action<string> log)
        {
            RemoveLogAll(log, log, log);
        }

        public static void RemoveLogAll(Action<string> log, Action<string> warning, Action<string> error)
        {
            if (log != null) LogHandle -= log;
            if (warning != null) LogWarningHandle -= warning;
            if (error != null) LogErrorHandle -= error;
        }

        /// <summary>
        /// 绑定控制台输出
        /// </summary>
        public static void BindConsoleLog(bool collapse = true, int logOutputMax = 1000)
        {
            BindDebug(new ConsoleDebug(collapse) { count = logOutputMax });
        }

        /// <summary>
        /// 移除控制台输出
        /// </summary>
        public static void RemoveConsoleLog()
        {
            RemoveDebug();
        }

#if SERVICE && WINDOWS
        /// <summary>
        /// 绑定窗体程序输出
        /// </summary>
        public static void BindFormLog(ListBox listBox, Brush backgroundColor = null)
        {
            BindDebug(new FormDebug(listBox, backgroundColor));
        }

        /// <summary>
        /// 移除窗体程序输出
        /// </summary>
        public static void RemoveFormLog()
        {
            RemoveDebug();
        }
#endif

        /// <summary>
        /// 绑定输出接口
        /// </summary>
        /// <param name="debug"></param>
        public static void BindDebug(IDebug debug)
        {
            if (Debug != null)
                RemoveDebug();
            Debug = debug;
            Output += debug.Output;
        }

        /// <summary>
        /// 移除输出接口
        /// </summary>
        public static void RemoveDebug()
        {
            if (Debug == null)
                return;
            Output -= Debug.Output;
            Debug = null;
        }
    }
}