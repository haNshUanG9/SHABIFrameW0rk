namespace Net.Share
{
    using global::System;
    using global::System.Net.Sockets;
    using global::System.Runtime.InteropServices;
    using global::System.Threading;

    /// <summary>
    /// 提供win32内核api类
    /// </summary>
    public static class Win32KernelAPI
    {
        /// <summary>
        /// <code>设置应用程序或驱动程序使用的最小定时器分辨率</code>
        /// 系统时钟间隔是个很少被关心到的系统标量，
        /// 它反映了系统产生时钟中断的频率，间隔越小频率越高，反之亦然。
        /// 每当时钟中断产生，系统相关的中断函数将会处理这个中断。
        /// 时钟中断处理函数会更新系统时间，检查内核调试信息等。
        /// </summary>
        /// <param name="uMilliseconds"></param>
        /// <returns></returns>
        [DllImport("winmm.dll", SetLastError = true)]
        public static extern uint timeBeginPeriod(uint uMilliseconds);

        /// <summary>
        /// 清除应用程序或驱动程序使用的最小定时器分辨率  
        /// </summary>
        /// <param name="uMilliseconds"></param>
        /// <returns></returns>
        [DllImport("winmm.dll", SetLastError = true)]
        public static extern uint timeEndPeriod(uint uMilliseconds);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public unsafe static extern int sendto([In] IntPtr socketHandle, [In] byte* pinnedBuffer, [In] int len, [In] SocketFlags socketFlags, [In] byte[] socketAddress, [In] int socketAddressSize);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public unsafe static extern int send([In] IntPtr socketHandle, [In] byte* pinnedBuffer, [In] int len, [In] SocketFlags socketFlags);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public static extern int select([In] int ignoredParameter, [In][Out] IntPtr[] readfds, [In][Out] IntPtr[] writefds, [In][Out] IntPtr[] exceptfds, [In] IntPtr nullTimeout);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public static extern int select([In] int ignoredParameter, [In][Out] IntPtr[] readfds, [In][Out] IntPtr[] writefds, [In][Out] IntPtr[] exceptfds, [In] ref TimeValue timeout);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public unsafe static extern int recv([In] IntPtr socketHandle, [In] byte* pinnedBuffer, [In] int len, [In] SocketFlags socketFlags);

        [DllImport("Kernel32.dll")]
        private static extern Boolean SetSystemTime([In, Out] SystemTime st);

        [DllImport("ws2_32.dll", SetLastError = true)]
        public static extern SocketError WSASendTo([In] IntPtr socketHandle, [In] ref WSABuffer buffer, [In] int bufferCount, out int bytesTransferred, [In] SocketFlags socketFlags, [In] byte[] socketAddress, [In] int socketAddressSize, [In] SafeHandle overlapped, [In] IntPtr completionRoutine);

        /// <summary>
        /// 设置系统时间
        /// </summary>
        /// <param name="newdatetime">新时间</param>
        /// <returns></returns>
        public static bool SetSysTime(DateTime newdatetime)
        {
            var st = new SystemTime
            {
                year = Convert.ToUInt16(newdatetime.Year),
                month = Convert.ToUInt16(newdatetime.Month),
                day = Convert.ToUInt16(newdatetime.Day),
                dayofweek = Convert.ToUInt16(newdatetime.DayOfWeek),
                hour = Convert.ToUInt16(newdatetime.Hour - TimeZone.CurrentTimeZone.GetUtcOffset(new DateTime(2001, 09, 01)).Hours),
                minute = Convert.ToUInt16(newdatetime.Minute),
                second = Convert.ToUInt16(newdatetime.Second),
                milliseconds = Convert.ToUInt16(newdatetime.Millisecond)
            };
            return SetSystemTime(st);
        }

        /// <summary>
        /// 调用系统蜂鸣，警报声
        /// </summary>
        /// <param name="frequency">声音频率（从37Hz到32767Hz）。在windows95中忽略</param>
        /// <param name="duration">声音的持续时间，以毫秒为单位。</param>
        /// <returns></returns>
        [DllImport("Kernel32.dll")]
        public static extern bool Beep(int frequency, int duration);

        /// <summary>
        /// 获取系统运行时间
        /// </summary>
        /// <returns></returns>
        [DllImport("kernel32.dll")]
        public static extern long GetTickCount64();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="lpBuffer"></param>
        [DllImport("kernel32.dll")]
        public static extern void GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("kernel32.dll")]
        public static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }
    }

    public struct TimeValue
    {
        public int Seconds;
        public int Microseconds;
    }

    [StructLayout(LayoutKind.Sequential)]
    public class SystemTime
    {
        public ushort year;
        public ushort month;
        public ushort dayofweek;
        public ushort day;
        public ushort hour;
        public ushort minute;
        public ushort second;
        public ushort milliseconds;
    }

    public struct WSABuffer
    {
        public int Length;
        public IntPtr Pointer;
    }

    internal class SafeNativeOverlapped : SafeHandle
    {
        internal SafeNativeOverlapped() : this(IntPtr.Zero)
        {
        }
        internal unsafe SafeNativeOverlapped(NativeOverlapped* handle) : this((IntPtr)handle)
        {
        }
        internal SafeNativeOverlapped(IntPtr handle) : base(IntPtr.Zero, true)
        {
            SetHandle(handle);
        }
        public override bool IsInvalid => handle == IntPtr.Zero;
        protected unsafe override bool ReleaseHandle()
        {
            IntPtr intPtr = Interlocked.Exchange(ref handle, IntPtr.Zero);
            if (intPtr != IntPtr.Zero)
            {
                Overlapped.Free((NativeOverlapped*)(void*)intPtr);
            }
            return true;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        public void Initialize()
        {
            dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        }
    }

    /// <summary>
    /// Win32 具名内核互斥体(跨进程互斥)。
    /// <para/>
    /// <b>为什么要有它</b>: 托管的 <c>System.Threading.Mutex</c> 在 IL2CPP 上不可用 ——
    /// Unity 2022.3 的 Windows IL2CPP 实测 <c>new Mutex(false, name)</c> 抛
    /// NotSupportedException("Specified method is not supported.")(命名 Semaphore/EventWaitHandle 同样不支持),
    /// 但那是 BCL 这个托管类的问题, 跟 kernel32 的互斥体没关系: P/Invoke 在 IL2CPP 上是支持的。
    /// 所以直接调 kernel32 —— 拿到的是一把"内核排队阻塞、同线程可重入、进程崩了自动放锁"的真互斥体,
    /// 比"每操作独占打开一个锁文件"少了 CreateFile/CloseHandle 的路径解析与句柄表开销, 也没有轮询。
    /// </summary>
    public static class Win32Mutex
    {
        public const uint WAIT_OBJECT_0 = 0x00000000;   // 拿到
        public const uint WAIT_ABANDONED = 0x00000080;  // 上一个持有者进程崩了: 锁已经归我们, 也算拿到
        public const uint WAIT_TIMEOUT = 0x00000102;    // 超时(用 INFINITE 时不会出现)
        public const uint WAIT_FAILED = 0xFFFFFFFF;     // 失败(句柄无效之类)
        public const uint INFINITE = 0xFFFFFFFF;

        /// <summary>CreateMutexW 之后 GetLastError() 得到这个值, 表示互斥体已存在(别人先建好了)</summary>
        public const int ERROR_ALREADY_EXISTS = 183;

        /// <summary>
        /// 创建或打开一个具名互斥体。名字要以 <c>Local\</c>(本会话) 或 <c>Global\</c>(跨会话, 需要特权) 开头。
        /// 返回句柄, 失败返回 IntPtr.Zero。用完必须 <see cref="CloseHandle"/>。
        /// </summary>
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateMutexW(IntPtr lpMutexAttributes, bool bInitialOwner, string lpName);

        /// <summary>加锁。<b>必须在拿到锁的同一个线程上调用 <see cref="ReleaseMutex"/></b>(互斥体是按线程持有的)。
        /// 返回 <see cref="WAIT_OBJECT_0"/> 或 <see cref="WAIT_ABANDONED"/> 都表示拿到了。</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        /// <summary>解锁。只有持有线程能调, 否则失败(ERROR_NOT_OWNER)</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ReleaseMutex(IntPtr hMutex);

        /// <summary>关句柄(= 不再使用这个内核对象; 不是放锁, 放锁用 ReleaseMutex)</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);
    }
}
