// 跨进程锁只给"PC 桌面"平台编译: Windows / macOS / Linux 的独立版, 以及编辑器 ——
// 只有这种环境才真可能同时跑起多个进程(客户端双开、编辑器+客户端一起跑)。
// 安卓 / iOS / WebGL / 主机等一律不加锁: 它们要么本来就是单进程, 要么根本没有这些内核对象,
// 每次读写就省掉一次系统调用。
// 用正向判断: 只有明确是"PC 桌面"才加锁, 以后冒出来的新平台默认落在"不加锁"这一边(安全: 不会去调不存在的 API)。
// 纯 .NET 构建(服务端/工具, 没有 UNITY_5_3_OR_NEWER)也按 PC 处理, 行为保持和以前一致。
#if UNITY_STANDALONE || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX || UNITY_EDITOR || !UNITY_5_3_OR_NEWER
#define DISK_DICT_MULTI_PROCESS    // PC 桌面: 读写前加跨进程锁
#else
#define DISK_DICT_SINGLE_PROCESS   // 其他平台(安卓 / iOS / WebGL / 主机…): 不加锁
#endif
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Net.Helper;
using Net.Share;

namespace Net.System
{
    /// <summary>
    /// 8 字节通用值槽: 同一块内存可以当各种基础类型读。
    /// 写进去用什么类型, 读出来就用什么类型 —— 它不做类型标记, 也不做转换。
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public struct Value8
    {
        [FieldOffset(0)] public long Long;
        [FieldOffset(0)] public ulong ULong;
        [FieldOffset(0)] public double Double;
        [FieldOffset(0)] public DateTime DateTime;
        [FieldOffset(0)] public int Int;
        [FieldOffset(0)] public uint UInt;
        [FieldOffset(0)] public float Float;
        [FieldOffset(0)] public short Short;
        [FieldOffset(0)] public ushort UShort;
        [FieldOffset(0)] public byte Byte;
        [FieldOffset(0)] public sbyte SByte;
        [FieldOffset(0)] public bool Bool;
        [FieldOffset(0)] public char Char;

        public static Value8 From(long value) => new() { Long = value };
        public static Value8 From(ulong value) => new() { ULong = value };
        public static Value8 From(double value) => new() { Double = value };
        public static Value8 From(int value) => new() { Int = value };
        public static Value8 From(uint value) => new() { UInt = value };
        public static Value8 From(float value) => new() { Float = value };
        public static Value8 From(short value) => new() { Short = value };
        public static Value8 From(ushort value) => new() { UShort = value };
        public static Value8 From(byte value) => new() { Byte = value };
        public static Value8 From(sbyte value) => new() { SByte = value };
        public static Value8 From(bool value) => new() { Bool = value };
        public static Value8 From(char value) => new() { Char = value };
        public static Value8 From(DateTime value) => new() { DateTime = value };

        public override readonly string ToString() => $"Value8(0x{Long:X16})";
    }

    /// <summary>
    /// 磁盘字典: 键是 string, 值存在单个文件里, 进程重启后还在, 支持超过 2GB。
    /// 键内部用 <c>key.CRCU64()</c>(XXH64, seed 0) 换算成 ulong —— 文件里存的是 64 位哈希, <b>不保存原始字符串</b>。
    /// <para/>
    /// 对外只有这一套 string 接口:
    /// <code>
    /// void SetValue&lt;T&gt;(string key, T value)              // 写
    /// T    GetValue&lt;T&gt;(string key, T defaultValue = default) // 读, 读不到返回 defaultValue
    /// bool TryGetValue&lt;T&gt;(string key, out T value)        // 读, 读不到返回 false
    /// bool HasKey(string key)                              // 键是否存在
    /// void DeleteKey(string key)                           // 删, 键不存在时静默无副作用
    /// </code>
    /// 泛型的读写会<b>按 T 自动分派到两条通道</b>, 调用方不用关心走哪条:
    /// <list type="bullet">
    /// <item><b>8 字节内联槽</b>(<see cref="Value8"/>): 基础类型(bool/char/sbyte/byte/short/ushort/int/uint/long/ulong/float/double)、
    /// 枚举、DateTime。直接按位存, 无序列化开销;</item>
    /// <item><b>变长大数据</b>: 其余全部(自定义结构体/类、string、decimal、数组/List…)。
    /// 用 Newtonsoft JSON 序列化后, 按 <see cref="BlockSize"/> 字节分块、用 next 指针串成链,
    /// 长度可以动态伸缩, 删掉或缩容腾出来的块回收到空闲链复用。</item>
    /// </list>
    /// 同一个键只会占其中一条通道, 改写类型时会把另一条清掉。
    /// <para/>
    /// <b>文件布局</b>(所有位置都是相对 <c>baseOffset</c> 的偏移):
    /// <code>
    /// [0, 128)              头部
    /// [heapEnd 往后追加]    entries 区 / buckets 区 / 1024 字节数据块, 都是从文件末尾 bump 分配出来的
    /// </code>
    /// entry 记录(偏移相对 entriesStart):
    /// <code>
    /// [0, 4)    hashCode    int   &gt;= 0 占用, -1 已删除
    /// [4, 8)    保留
    /// [8, 16)   next        long  同桶下一个 entry 的相对偏移, -1 链尾
    /// [16, 24)  value8      8B    内联小值槽
    /// [24, 32)  dataHead    long  数据链首块的绝对偏移, -1 无数据
    /// [32, 40)  dataLength  long  数据字节数
    /// [40, 48)  key         ulong 键
    /// </code>
    /// 数据块(整块 <see cref="BlockSize"/> 字节):
    /// <code>
    /// [0, 8)      next      long  下一块的绝对偏移, -1 链尾
    /// [8, 1024)   payload   1016  字节数据
    /// </code>
    /// 需要块数 = ceil(长度 / 1016)。500 字节占 1 块, 2000 字节占 2 块。
    /// <para/>
    /// <b>为什么能超过 2GB</b>: entry 偏移 / bucket 值 / 块偏移全是 <c>long</c>, 头部的容量和计数也是 long。
    /// entries 区扩容时会在文件末尾重新分配一块更大的、把旧数据拷过去, 旧空间废弃;
    /// 因为 entry 偏移存的是<b>相对 entriesStart 的偏移</b>, 搬完只要改头里一个字段, 不用重写任何指针。
    /// 数据块用绝对偏移引用, 永远不会移动。
    /// <para/>
    /// <b>已知限制</b>:
    /// <list type="bullet">
    /// <item>文件只增不减, 扩容废弃的旧 entries/buckets 空间不回收(总量约为当前 entries 区的体积, 相对数据块是小头);</item>
    /// <item><b>加锁范围</b>: 只有"<b>有文件路径 + 不是单进程平台</b>"的字典才会在每次读写(含 <c>Count</c> 之类的属性)前加一把跨进程锁
    /// (见 <see cref="EnterLock"/>): <b>Windows 用 win32 具名内核互斥体</b>(<c>kernel32!CreateMutexW</c>,
    /// 内核排队阻塞、同线程可重入、进程崩了自动放锁), 其他平台用 <c>{path}.lock</c> 的独占打开兜底。
    /// 所以同一个文件被多个实例、多个进程同时读写也是安全的。
    /// <b>注意</b>: 锁文件那条路(非 Windows)是按句柄独占的, 别在一个操作里嵌套另一个同文件的操作(会自己等自己)。
    /// <b>以下情况完全不加锁</b>: 非 PC 桌面平台(安卓 / iOS / WebGL / 主机…, 见文件头的 <c>DISK_DICT_SINGLE_PROCESS</c>),
    /// 以及用没有路径的流(比如 MemoryStream)构造的字典 —— 这些场景要自己保证不并发访问,
    /// 多线程并发会互相踩 <c>_entryBuffer</c> 和流位置, 数据会坏;
    /// <b>另外带路径的流必须是不缓冲的</b>(<c>bufferSize: 1</c>, 也就是 <see cref="DefaultBufferSize"/>),
    /// 否则各实例自己的流缓冲会互相覆盖, 加锁也救不回来;</item>
    /// <item>一条数据链上的块不连续, 读 MB 级数据是每 1016 字节一次 seek, 比顺序读慢很多;</item>
    /// <item>没有崩溃一致性, 写到一半断电会留下不自洽的文件;</item>
    /// <item>键固定是 ulong, 比较器固定为 ulong 的默认比较器, 不再作为构造参数;</item>
    /// <item>走 string 重载时键是 64 位哈希, <b>不保存原始字符串</b> —— 拿不到原来的 key, 也没法遍历出键名, 要显示原串得把 key 放进值里;</item>
    /// <item>走 JSON 的类型读写都贵, 而且存下来的字节跟类型定义绑定, 改字段名/结构可能导致旧数据读不出来;</item>
    /// <item>string 版的 GetValue / TryGetValue 读不到(键不存在 / 类型对不上 / JSON 坏了)不抛异常, 分别返回 defaultValue / false;
    /// 但 SetValue 遇到<b>非法 UTF-16 字符串</b>(比如含孤立代理项)会抛 EncoderFallbackException —— 这种字符串没法无损写进去, 与其静默存成替换字符不如报错;</item>
    /// <item>没实现 IDictionary&lt;string, T&gt; —— 双通道的值语义映射不到那个接口上, 而且键只有哈希、没法枚举, 这是有意的。</item>
    /// </list>
    /// </summary>
    public unsafe class DiskDictionary : IDisposable
    {
        /// <summary>文件头的键类型标记。键固定是 ulong, 这里就是个格式标识</summary>
        private const int KeyTypeMarker = 1;

        /// <summary>文件头魔数, ASCII 的 "DFIL"</summary>
        public const int Magic = 0x4C494644;
        /// <summary>文件格式版本</summary>
        public const int FileVersion = 1;
        /// <summary>头部长度</summary>
        public const int HeaderSize = 128;
        /// <summary>数据块整块大小</summary>
        public const int BlockSize = 1024;
        /// <summary>每个数据块头部的 next 指针长度</summary>
        public const int BlockHeaderSize = 8;
        /// <summary>每个数据块能装的数据字节数</summary>
        public const int BlockPayloadSize = BlockSize - BlockHeaderSize;
        /// <summary>表示"空"的偏移量</summary>
        public const long None = -1;
        /// <summary>
        /// 默认文件流缓冲区大小。1 表示<b>不开缓冲</b>。
        /// 这个类的访问模式是随机 seek, 4KB 缓冲会把用不到的邻居数据也读进来, 实测反而更慢;
        /// 更要紧的是 <b>缓冲会让写锁失效</b> —— 另一个实例会从自己的缓冲里读到旧内容,
        /// 于是拿着过期的头部(比如已经废弃的 entriesStart)去写, 排队就白排了。
        /// </summary>
        public const int DefaultBufferSize = 1;

        // ---- 头部字段偏移 ----
        private const int HdrMagic = 0;          // int
        private const int HdrVersion = 4;        // int
        private const int HdrBucketCount = 8;    // long
        private const int HdrCapacity = 16;      // long, entry 槽位总数
        private const int HdrCount = 24;         // long, 高水位线(含已删除槽位)
        private const int HdrFreeList = 32;      // long, entry 空闲链头(相对 entriesStart)
        private const int HdrFreeCount = 40;     // long
        private const int HdrEntriesStart = 48;  // long, 绝对
        private const int HdrBucketsStart = 56;  // long, 绝对
        private const int HdrBlockFreeHead = 64; // long, 绝对
        private const int HdrBlockUsed = 72;     // long
        private const int HdrBlockFree = 80;     // long
        private const int HdrHeapEnd = 88;       // long, bump 分配指针, 绝对
        private const int HdrTypeMarker = 96;    // int
        // [100, 128) 是留给调用方的"存档版本"区(以前没用):
        private const int HdrDataVersion = 100;  // int, 调用方记的<存档版本枚举>: 同一个存档布局的版本用同一个值

        // ---- entry 字段偏移(相对 entriesStart) ----
        private const int EntryHashCode = 0;     // int
        private const int EntryNext = 8;         // long
        private const int EntryValue8 = 16;      // 8 字节
        private const int EntryDataHead = 24;    // long
        private const int EntryDataLength = 32;  // long
        private const int EntryKey = 40;         // ulong 键, 8 字节

        // ---- 数据块字段偏移(相对块起始, 绝对偏移引用) ----
        private const int BlockNext = 0;         // long

        /// <summary>单个 entry 记录的字节长度, 也就是 entry 偏移量的步长</summary>
        public static readonly int EntrySize = EntryKey + Align8(sizeof(ulong));

        private readonly Stream _stream;
        private readonly bool _ownsStream;
        private readonly long _baseOffset;
        private static readonly IEqualityComparer<ulong> _comparer = EqualityComparer2<ulong>.CreateDefaultEqualityComparer();
        private readonly byte[] _headerBuffer = new byte[HeaderSize];
        private readonly byte[] _entryBuffer = new byte[EntrySize];
        private readonly byte[] _scratch = new byte[8];
        private bool _disposed;

#if DISK_DICT_MULTI_PROCESS
        /// <summary>
        /// Windows 上的跨进程互斥体句柄(构造时建一次, Dispose 时关)。非 Windows 平台、或互斥体建不出来时为
        /// <see cref="IntPtr.Zero"/>, 那时退回用下面的锁文件。
        /// <para/>
        /// 为什么 Windows 走它: IL2CPP 不支持托管的 <c>System.Threading.Mutex</c>(抛 NotSupportedException),
        /// 但 kernel32 的互斥体跟 BCL 无关, P/Invoke 在 IL2CPP 上可用; 它内核排队阻塞、同线程可重入、
        /// 进程崩了自动放锁, 而且没有"每次操作一次 CreateFile/CloseHandle"的路径解析与句柄表开销。
        /// </summary>
        private IntPtr _mutexHandle;
        /// <summary>跨进程锁文件路径 = 数据文件路径 + ".lock"(只在不用内核互斥体的平台上有值; 无路径的流为 null)</summary>
        private string _lockPath;
        /// <summary>锁文件句柄。<b>关掉句柄就是放锁</b>; 没持有时为 null。</summary>
        private FileStream _lockFile;
        /// <summary>具名互斥体的前缀(Local\ = 本会话, 不需要跨会话的 Global\ 特权)</summary>
        private const string MutexPrefix = "Local\\GameDesigner.DiskDictionary.";
        /// <summary>锁文件扩展名: 数据文件旁边一个 0 字节的 <c>{path}.lock</c></summary>
        private const string LockFileSuffix = ".lock";
#endif

        /// <summary>
        /// 严格 UTF8: 遇到非法 UTF-16(比如孤立代理项)直接抛 EncoderFallbackException,
        /// 而不是像默认编码器那样静默替换成替换字符 —— 静默替换会让写进去的字符串读出来变了样。
        /// </summary>
        private static readonly UTF8Encoding Utf8 = new(false, true);

        /// <summary>文件路径。用流构造且不是 FileStream 时为 null</summary>
        public string FilePath { get; }
        /// <summary>流是不是构造函数自己开出来的。true 表示 Dispose 时会连流一起关掉</summary>
        public bool OwnsStream => _ownsStream;
        /// <summary>本字典的数据在流里的起始位置</summary>
        public long BaseOffset => _baseOffset;
        public IEqualityComparer<ulong> Comparer => _comparer;

        /// <summary>键值对数量, 实时从文件头读</summary>
        public long Count { get { using (Guard()) return ReadLongAt(HdrCount) - ReadLongAt(HdrFreeCount); } }
        /// <summary>entry 槽位总数</summary>
        public long Capacity { get { using (Guard()) return ReadLongAt(HdrCapacity); } }
        /// <summary>哈希桶数量</summary>
        public long BucketCount { get { using (Guard()) return ReadLongAt(HdrBucketCount); } }
        /// <summary>entry 槽位高水位线(含已删除槽位)</summary>
        public long UsedSlotCount { get { using (Guard()) return ReadLongAt(HdrCount); } }
        /// <summary>空闲 entry 槽位数量</summary>
        public long FreeCount { get { using (Guard()) return ReadLongAt(HdrFreeCount); } }
        /// <summary>空闲 entry 链头偏移(相对 entriesStart), -1 为空</summary>
        public long FreeListHead { get { using (Guard()) return ReadLongAt(HdrFreeList); } }
        /// <summary>正在被使用的数据块数量</summary>
        public long BlockUsedCount { get { using (Guard()) return ReadLongAt(HdrBlockUsed); } }
        /// <summary>空闲链上可复用的数据块数量</summary>
        public long BlockFreeCount { get { using (Guard()) return ReadLongAt(HdrBlockFree); } }
        /// <summary>bump 分配指针, 也就是数据总占用到哪了(绝对偏移)</summary>
        public long HeapEnd { get { using (Guard()) return ReadLongAt(HdrHeapEnd); } }
        /// <summary>从 baseOffset 到文件末尾的长度(含扩容废弃的空间)</summary>
        public long FileLength { get { using (Guard()) return _stream.Length - _baseOffset; } }

        /// <summary>
        /// 存档版本标志(按位): 每一位代表<b>一种存档布局</b>, 用 <c>|</c> 组合表示"这几种布局我都能读"。
        /// <para/>
        /// <b>命名规则</b>: <c>V1, V2, V3…</c> 就是客户端版本号(不是单独的"布局位"命名空间) ——
        /// <list type="bullet">
        /// <item>新版本是<b>全新布局</b> → 取一个还没用过的 bit(2 的幂): 比如 V6 = <c>1 &lt;&lt; 4</c>;</item>
        /// <item>新版本和某些旧版本<b>布局相同</b> → 把它们的值或起来: 比如 <c>V5 = V1 | V3</c>, 表示 v5 的存档布局
        /// 同时等于 v1 和 v3 的布局, 于是 v5 能直接读 v1/v3 留下的档。</item>
        /// </list>
        /// <para/>
        /// 判断规则见 <see cref="CheckDataVersion"/>: 文件里的标志和当前版本<b>按位与有交集</b>就保留(并把位并进去),
        /// 没交集才清空重建。<b>注意</b>: 新的布局必须取"没用过的 2 的幂", 别拍一个 3、5 这种看起来像"第三组"的值 ——
        /// 那是两个位或起来的含义, 会跟别的版本意外兼容。
        /// </summary>
        [Flags]
        public enum StorageVersion
        {
            None = 0,

            // 最早的四种布局, 各占一个 bit
            V1 = 1 << 0,
            V2 = 1 << 1,
            V3 = 1 << 2,
            V4 = 1 << 3,

            // 后面的客户端版本: 布局和旧版本一样就把它们或起来; 是全新布局就取下一个没用过的 bit
            V5 = V1 | V3,     // = 5: 布局同 v1 / v3
            V6 = 1 << 4,      // 全新布局
            V7 = 1 << 5,
            V8 = 1 << 6,
        }

        /// <summary>
        /// <b>当前存档版本 —— 数据布局有变动就只改这一行</b>(其它地方都不用动)。
        /// 布局没变就保持原值(老存档继续用); 和多个旧版本共用布局就用别名或把布局位或起来,
        /// 例如 <c>= StorageVersion.V5;</c> / <c>= StorageVersion.V1 | StorageVersion.V3;</c>
        /// <para/>
        /// 打开存档时调一次 <see cref="CheckDataVersion"/> 即可完成校验/清空重建。
        /// </summary>
        public const StorageVersion CurrentVersion = StorageVersion.V1;

        /// <summary>
        /// 头里记录的<b>存档版本标志</b>: <b>它就是版本号, 也是决定清空重建的依据</b>。
        /// 每个客户端版本占一个 bit(见 <see cref="StorageVersion"/>), 新版本如果和几个旧版本共用同一套布局,
        /// 就把那几个 bit 或起来(例如 <c>V5 = V1 | V3</c>)。
        /// 打开时按"<b>按位与有交集</b>"判断兼容 —— 有交集就保留旧档, 没交集才清空重建,
        /// 所以 <c>V1 | V3</c> 的客户端能直接读 V1 或 V3 留下的档, 而 V2 那一路的档照样会被清掉。
        /// 校对/写入用 <see cref="CheckDataVersion"/> / <see cref="EnsureDataVersion"/>。<c>None</c>(0) = 还没记过。
        /// </summary>
        public StorageVersion DataVersion
        {
            get { using (Guard()) { LoadHeader(); return (StorageVersion)HdrInt(HdrDataVersion); } }
            set { using (Guard()) { LoadHeader(); SetHdrInt(HdrDataVersion, (int)value); StoreHeader(); } }
        }

        /// <summary>
        /// 用 <see cref="CurrentVersion"/> 校对存档版本 —— 打开存档后调一次就行(通常放在管理器的 Start 里)。
        /// 返回 true 表示这份档和当前版本不兼容、<b>已经清空重建</b>了(调用方可以打个日志);
        /// 返回 false 表示兼容(或本来就是个全新空档) —— 数据原样保留。
        /// <para/>
        /// <paramref name="forceReset"/> = true 时无视版本标志、直接清空重建(用于"版本标志没变、但格式就是不兼容"的紧急情况)。
        /// <para/>
        /// 所以"数据布局改了"只需要把 <see cref="CurrentVersion"/> 换成新的布局位/别名, 调用方一行都不用改。
        /// </summary>
        public bool CheckDataVersion(bool forceReset = false)
            => EnsureDataVersion(CurrentVersion, forceReset);

        /// <summary>
        /// 校对<b>存档版本标志</b>: 文件里记的值和 <paramref name="flags"/> <b>没有交集</b>、或 <paramref name="forceReset"/> 为 true 时,
        /// <b>清空整份数据重建</b>(文件保留: 值全清、数据块回空闲链)并把 <paramref name="flags"/> 写进头部, 返回 true。
        /// 有交集时不重建, 但会把自己多出来的那几位<b>并</b>进文件头(只加位、不缩位) ——
        /// 这样"兄弟版本"(比如 <c>V1 | V3</c> 里的另一支)下次打开也能认这份档。
        /// <para/>
        /// 全新空档(还没记过版本、也没数据)只会写上新版本号, 不算"重建"。
        /// 注意别传 <c>None</c>(0 和谁都没交集, 等于每次都清)。
        /// </summary>
        public bool EnsureDataVersion(StorageVersion flags, bool forceReset = false)
        {
            ThrowIfDisposed();
            using (Guard())
            {
                LoadHeader();
                int stored = HdrInt(HdrDataVersion);
                int want = (int)flags;
                if (stored == 0 && HdrLong(HdrCount) - HdrLong(HdrFreeCount) == 0 && !forceReset)
                {
                    // 全新空档: 直接记上版本标志就行, 没什么可清的
                    SetHdrInt(HdrDataVersion, want);
                    StoreHeader();
                    return false;
                }
                if (!forceReset && (stored & want) != 0)
                {
                    int merged = stored | want;       // 只加位不缩位, 让兄弟版本也认这份档
                    if (merged != stored)
                    {
                        SetHdrInt(HdrDataVersion, merged);
                        StoreHeader();
                    }
                    return false;
                }
                ClearCore();                          // 值全清 + 数据块回收, 文件本身不删
                SetHdrInt(HdrDataVersion, want);
                StoreHeader();
                return true;
            }
        }

        /// <summary>
        /// 打开(或创建)一个文件字典。文件已存在且是合法的大文件字典时直接加载, 否则按 capacity 新建。
        /// 流由本对象自己开关, Dispose 时会关掉。
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <param name="capacity">新建时的初始容量, 已存在的文件会忽略该参数</param>
        /// <param name="bufferSize">FileStream 缓冲区大小</param>
        public DiskDictionary(string path, long capacity = 1, int bufferSize = DefaultBufferSize)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentNullException(nameof(path));
            if (capacity < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量不能为负数!");
            if (bufferSize <= 0)
                bufferSize = DefaultBufferSize;

            FilePath = path;
#if DISK_DICT_MULTI_PROCESS
            CreateLock(Path.GetFullPath(path));
#endif

            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            bool existed = File.Exists(path);
            _stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize);
            _ownsStream = true;
            _baseOffset = 0;
            try
            {
                // 建表/校验也是一次写(写头部、填桶): 两个进程同时建同一个新文件会互相踩, 所以也在锁里做
                using (Guard()) Open(capacity);
            }
            catch
            {
                _stream.Dispose();
                if (!existed)
                {
                    try { File.Delete(path); } catch { }
                }
                throw;
            }
        }

        /// <summary>
        /// 用一个调用方提供的流建文件字典。可以自己控 FileShare、用 MemoryStream 做测试,
        /// 或者把多个字典打进同一个容器文件(配合 baseOffset)。
        /// <para/>
        /// 流必须可读、可定位。只读流也行(纯查询场景), 但那样只能读, 一写流自己会抛 NotSupportedException。
        /// 注意 <b>leaveOpen 默认是 false</b> —— 和 StreamReader/BinaryWriter 一样, Dispose 时会把流也关掉。
        /// </summary>
        /// <param name="stream">底层存储流, 必须可读可 Seek。
        /// <b>多实例/多进程写同一个文件时, 流必须是不缓冲的</b>(FileStream 的 bufferSize 传 1),
        /// 否则各写各的流缓冲会互相覆盖, 写锁也救不回来。</param>
        /// <param name="capacity">新建时的初始容量, 流里已经有合法数据时忽略该参数</param>
        /// <param name="leaveOpen">true 表示 Dispose 时不关流</param>
        /// <param name="baseOffset">本字典的数据在流里的起始位置, 默认 0</param>
        public DiskDictionary(Stream stream, long capacity = 1, bool leaveOpen = false, long baseOffset = 0)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            if (!stream.CanRead)
                throw new ArgumentException("流必须可读!", nameof(stream));
            if (!stream.CanSeek)
                throw new ArgumentException("流必须可定位(Seek), 不支持 Seek 的流用不了!", nameof(stream));
            if (capacity < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量不能为负数!");
            if (baseOffset < 0)
                throw new ArgumentOutOfRangeException(nameof(baseOffset), "基偏移不能为负数!");
            if (baseOffset > stream.Length)
                throw new ArgumentOutOfRangeException(nameof(baseOffset), $"基偏移 {baseOffset} 超过了流的长度 {stream.Length}!");

            _stream = stream;
            _ownsStream = !leaveOpen;
            _baseOffset = baseOffset;
            FilePath = (stream as FileStream)?.Name;
#if DISK_DICT_MULTI_PROCESS
            if (FilePath != null)
                CreateLock(Path.GetFullPath(FilePath));
#endif

            try
            {
                // 同 path 版: 建表/校验也是写, 要跟别的实例/进程排队
                using (Guard()) Open(capacity);
            }
            catch
            {
                if (_ownsStream)
                    _stream.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 定下这个字典用哪种跨进程锁(构造时调一次):
        /// <list type="bullet">
        /// <item><b>Windows</b> — 建一个具名内核互斥体(<c>kernel32!CreateMutexW</c>), 句柄常驻, 加锁 = <c>WaitForSingleObject</c>;</item>
        /// <item><b>其他平台</b>(或者互斥体建不出来) — 用 <c>{path}.lock</c> 的独占打开当锁;</item>
        /// </list>
        /// 名字取"文件全路径的 XXH64", 所以同一个文件的多个实例、多个进程算出来是同一个互斥体。
        /// </summary>
        private void CreateLock(string fullPath)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // Windows 路径不区分大小写: 大小写不同其实是同一个文件, 统一降为小写免得算出两个互斥体
                string name = MutexPrefix + fullPath.ToLowerInvariant().CRCU64().ToString("X16");
                _mutexHandle = Win32Mutex.CreateMutexW(IntPtr.Zero, false, name);
                if (_mutexHandle != IntPtr.Zero)
                    return;   // 建不出来(极少见)就退回锁文件, 别让整个字典打不开
            }
            _lockPath = fullPath + LockFileSuffix;
        }

        /// <summary>
        /// 作用域锁, 用 <c>using (Guard()) { ... }</c> 包住一次操作。
        /// Windows(内核互斥体)下嵌套是安全的(互斥体可重入); <b>非 Windows 的锁文件兜底路径下不要嵌套</b>
        /// (按句柄独占, 自己再嵌套一次就会等自己)。
        /// 单进程平台 / 无路径的流上它就是空操作。
        /// </summary>
        private readonly struct OpLock : IDisposable
        {
            private readonly DiskDictionary _owner;
            public OpLock(DiskDictionary owner) { _owner = owner; owner.EnterLock(); }
            public void Dispose() => _owner.ExitLock();
        }

        private OpLock Guard() => new(this);

        /// <summary>
        /// 进锁。<b>只在可能多进程的平台上编译, 且只有"有文件路径"的流才真的加锁</b> ——
        /// Windows 上等的是具名内核互斥体(<c>WaitForSingleObject</c>), 其他平台是独占打开 <c>{path}.lock</c>。
        /// 单进程平台(安卓 / iOS / WebGL / WSA)和没有路径的流(比如 MemoryStream)上这里是空操作 ——
        /// 这两种场景要自己保证不并发访问, 多线程会互相踩 _entryBuffer 和流位置把数据搞坏。
        /// 两条路都必须<b>在同一个线程上</b>配对调用 <see cref="ExitLock"/>(互斥体/文件句柄都是按线程-句柄来的)。
        /// </summary>
        private void EnterLock()
        {
#if DISK_DICT_MULTI_PROCESS
            if (_mutexHandle != IntPtr.Zero)
            {
                // Windows: 内核排队阻塞(不是轮询)。WAIT_ABANDONED = 上一个持有者进程崩了、锁已经归我们, 同样算拿到。
                // 用 INFINITE 不设超时: 持锁方只占一个读写操作的时间, 进程崩了内核会替它放锁, 不会永久挂住。
                Win32Mutex.WaitForSingleObject(_mutexHandle, Win32Mutex.INFINITE);
                return;
            }
            if (_lockPath == null)
                return;
            while (true)
            {
                try
                {
                    // 独占打开锁文件 = 拿到跨进程锁。FileShare.None 由内核强制:
                    // 别的进程(或本进程别的句柄)还开着这个文件, 这里就抛 IOException。
                    // bufferSize 给 1: 锁文件是 0 字节, 不需要缓冲。
                    _lockFile = new FileStream(_lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1);
                    return;
                }
                catch (IOException)
                {
                    // 正被别人占着: 睡 1ms 再试。不设超时 —— 调用方语义就是"等别人操作完",
                    // 持锁方每次只占一个读写操作的时间, 进程崩掉时内核会替它放锁。
                    Thread.Sleep(1);
                }
                catch (UnauthorizedAccessException)
                {
                    // 锁文件被杀软之类的工具以独占方式占着读, 对互斥来说是一回事: 等一下再试
                    Thread.Sleep(1);
                }
            }
#endif
        }

        private void ExitLock()
        {
#if DISK_DICT_MULTI_PROCESS
            if (_mutexHandle != IntPtr.Zero)
            {
                try { _stream.Flush(); } catch (ObjectDisposedException) { }
                Win32Mutex.ReleaseMutex(_mutexHandle);   // 必须在拿到锁的同一个线程上放
                return;
            }
            var file = _lockFile;
            if (file == null)
                return;
            _lockFile = null;
            // 放锁前必须先把缓冲刷出去 —— 否则别的进程/实例拿到锁时, 从它自己的流缓冲里读到的还是旧内容,
            // 排队就白排了, 照样会各写各的把文件写坏。
            // 流可能已经被 Dispose 了(那是调用方在别的线程上跟操作抢), 那种情况下没什么可刷的, 吞掉别让放锁失败。
            try { _stream.Flush(); }
            catch (ObjectDisposedException) { }
            try { file.Dispose(); } catch { }   // 关掉句柄 = 放锁
#endif
        }

        /// <summary>
        /// 整块区域长度不够一个头、或者魔数为 0(全零区域, 典型是预先 SetLength 出来的容器空间),
        /// 都当成新表来建; 否则校验并加载。
        /// </summary>
        private void Open(long capacity)
        {
            if (AvailableLength >= HeaderSize && ReadIntAt(HdrMagic) != 0)
                ValidateHeader();
            else
                Initialize(capacity);
        }

        /// <summary>从 baseOffset 到流末尾还有多少字节</summary>
        private long AvailableLength => _stream.Length - _baseOffset;

        /// <summary>出错信息里用的名字, 没路径的流就用流类型名</summary>
        private string SourceName => FilePath ?? ("<" + _stream.GetType().Name + ">");

        //=====================================================================
        // 初始化 / 校验
        //=====================================================================

        private void Initialize(long capacity)
        {
            if (capacity > int.MaxValue)
                throw new NotSupportedException($"容量 {capacity} 超过了 int 上限, 桶数算不出来!");
            int bucketCount = HashHelpers.GetPrime(capacity < 1 ? 1 : (int)capacity);

            SetHdrInt(HdrMagic, Magic);
            SetHdrInt(HdrVersion, FileVersion);
            SetHdrLong(HdrBucketCount, bucketCount);
            SetHdrLong(HdrCapacity, bucketCount);
            SetHdrLong(HdrCount, 0);
            SetHdrLong(HdrFreeList, None);
            SetHdrLong(HdrFreeCount, 0);
            SetHdrLong(HdrBlockFreeHead, None);
            SetHdrLong(HdrBlockUsed, 0);
            SetHdrLong(HdrBlockFree, 0);
            SetHdrLong(HdrHeapEnd, HeaderSize);   // 堆从头部之后开始
            SetHdrLong(HdrEntriesStart, 0);
            SetHdrLong(HdrBucketsStart, 0);
            SetHdrInt(HdrTypeMarker, GetTypeMarker());
            SetHdrInt(HdrDataVersion, 0);        // 新建档: 存档版本枚举留给调用方写(见 EnsureDataVersion)
            StoreHeader();

            long entriesStart = AllocFromHeader((long)bucketCount * EntrySize);
            long bucketsStart = AllocFromHeader((long)bucketCount * 8);
            SetHdrLong(HdrEntriesStart, entriesStart);
            SetHdrLong(HdrBucketsStart, bucketsStart);
            StoreHeader();

            FillBuckets(bucketsStart, bucketCount);
        }

        private void ValidateHeader()
        {
            LoadHeader();
            int magic = HdrInt(HdrMagic);
            if (magic != Magic)
                throw new InvalidDataException($"不是大文件字典格式: {SourceName}");
            int version = HdrInt(HdrVersion);
            if (version != FileVersion)
                throw new InvalidDataException($"大文件字典版本不匹配, 文件版本={version}, 当前版本={FileVersion}: {SourceName}");
            if (HdrInt(HdrTypeMarker) != GetTypeMarker())
                throw new InvalidDataException($"大文件字典的键类型不匹配, 期望 ulong 键: {SourceName}");

            long bucketCount = HdrLong(HdrBucketCount);
            long capacity = HdrLong(HdrCapacity);
            long count = HdrLong(HdrCount);
            long freeCount = HdrLong(HdrFreeCount);
            long freeList = HdrLong(HdrFreeList);
            long entriesStart = HdrLong(HdrEntriesStart);
            long bucketsStart = HdrLong(HdrBucketsStart);
            long heapEnd = HdrLong(HdrHeapEnd);
            long blockFreeHead = HdrLong(HdrBlockFreeHead);
            long blockFree = HdrLong(HdrBlockFree);

            if (bucketCount <= 0 || capacity <= 0 || count < 0 || count > capacity || freeCount < 0 || freeCount > count)
                throw new InvalidDataException($"头部计数非法: bucketCount={bucketCount} capacity={capacity} count={count} freeCount={freeCount}: {SourceName}");
            if (bucketCount != capacity)
                throw new InvalidDataException($"桶数 {bucketCount} 与容量 {capacity} 不相等, 头部已损坏: {SourceName}");
            if (entriesStart < HeaderSize || bucketsStart < HeaderSize || heapEnd < HeaderSize
                || entriesStart + capacity * EntrySize > heapEnd || bucketsStart + bucketCount * 8 > heapEnd)
                throw new InvalidDataException($"区域起点非法: entriesStart={entriesStart} bucketsStart={bucketsStart} heapEnd={heapEnd}: {SourceName}");
            if (AvailableLength < heapEnd)
                throw new InvalidDataException($"文件被截断了, 长度 {AvailableLength} 不够 {heapEnd}: {SourceName}");
            // 空闲链头必须和空闲数对得上, 否则插入时会拿 -1 当偏移去读写, 直接把头冲掉
            if (freeCount == 0 ? freeList != None
                               : freeList < 0 || freeList % EntrySize != 0 || freeList >= count * EntrySize)
                throw new InvalidDataException($"entry 空闲链头非法: freeCount={freeCount} freeList={freeList}: {SourceName}");
            if (blockFree == 0 ? blockFreeHead != None
                               : blockFreeHead < HeaderSize || blockFreeHead % 8 != 0 || blockFreeHead + BlockSize > heapEnd)
                throw new InvalidDataException($"数据块空闲链头非法: blockFree={blockFree} blockFreeHead={blockFreeHead}: {SourceName}");
        }

        private static int GetTypeMarker() => KeyTypeMarker;

        //=====================================================================
        // 文件读写原语 (position 都是相对 baseOffset 的偏移)
        //=====================================================================

        private static int Align8(int value) => (value + 7) & ~7;

        private static long Align8(long value) => (value + 7) & ~7L;

        private void EnsureLength(long neededLength)
        {
            // 只增长不缩短 —— 容器模式下这个表前后可能还有别的表, 缩短会把别人截掉
            long abs = _baseOffset + neededLength;
            if (_stream.Length < abs)
                _stream.SetLength(abs);
        }

        private void ReadAt(long position, byte[] buffer, int count)
        {
            ReadAt(position, buffer, 0, count);
        }

        private void ReadAt(long position, byte[] buffer, int bufferOffset, int count)
        {
            _stream.Position = _baseOffset + position;
            int read = 0;
            while (read < count)
            {
                int n = _stream.Read(buffer, bufferOffset + read, count - read);
                if (n <= 0)
                    throw new EndOfStreamException($"文件读取失败, 位置={position}, 数据可能已损坏: {SourceName}");
                read += n;
            }
        }

        private void WriteAt(long position, byte[] buffer, int count)
        {
            WriteAt(position, buffer, 0, count);
        }

        private void WriteAt(long position, byte[] buffer, int bufferOffset, int count)
        {
            _stream.Position = _baseOffset + position;
            _stream.Write(buffer, bufferOffset, count);
        }

        private int ReadIntAt(long position)
        {
            ReadAt(position, _scratch, 4);
            fixed (byte* p = _scratch)
                return *(int*)p;
        }

        private long ReadLongAt(long position)
        {
            ReadAt(position, _scratch, 8);
            fixed (byte* p = _scratch)
                return *(long*)p;
        }

        private void WriteLongAt(long position, long value)
        {
            fixed (byte* p = _scratch)
                *(long*)p = value;
            WriteAt(position, _scratch, 8);
        }

        private void LoadHeader()
        {
            ReadAt(0, _headerBuffer, HeaderSize);
        }

        private void StoreHeader()
        {
            WriteAt(0, _headerBuffer, HeaderSize);
        }

        private int HdrInt(int offset)
        {
            fixed (byte* p = _headerBuffer)
                return *(int*)(p + offset);
        }

        private long HdrLong(int offset)
        {
            fixed (byte* p = _headerBuffer)
                return *(long*)(p + offset);
        }

        private void SetHdrInt(int offset, int value)
        {
            fixed (byte* p = _headerBuffer)
                *(int*)(p + offset) = value;
        }

        private void SetHdrLong(int offset, long value)
        {
            fixed (byte* p = _headerBuffer)
                *(long*)(p + offset) = value;
        }

        //=====================================================================
        // 分配器
        //=====================================================================

        /// <summary>从文件末尾追加分配, 只增长不回收。注意调用前要保证 _headerBuffer 是最新的</summary>
        private long AllocFromHeader(long size)
        {
            size = Align8(size);
            long pos = HdrLong(HdrHeapEnd);
            SetHdrLong(HdrHeapEnd, pos + size);
            EnsureLength(pos + size);
            return pos;
        }

        private void FillBuckets(long bucketsStart, long bucketCount)
        {
            const int chunk = 512;
            var buffer = new byte[chunk * 8];
            fixed (byte* p = buffer)
            {
                var q = (long*)p;
                for (int i = 0; i < chunk; i++)
                    q[i] = None;
            }
            long remaining = bucketCount;
            long pos = bucketsStart;
            while (remaining > 0)
            {
                int n = (int)(remaining < chunk ? remaining : chunk);
                WriteAt(pos, buffer, n * 8);
                pos += (long)n * 8;
                remaining -= n;
            }
        }

        /// <summary>取一个数据块, 优先复用空闲链上的块, 链空才在文件末尾新开一块</summary>
        private long AllocBlockFromHeader()
        {
            long block = HdrLong(HdrBlockFreeHead);
            if (block != None)
            {
                SetHdrLong(HdrBlockFreeHead, ReadLongAt(block + BlockNext));
                SetHdrLong(HdrBlockFree, HdrLong(HdrBlockFree) - 1);
            }
            else
            {
                block = AllocFromHeader(BlockSize);
            }
            SetHdrLong(HdrBlockUsed, HdrLong(HdrBlockUsed) + 1);
            return block;
        }

        /// <summary>把一个数据块挂回空闲链</summary>
        private void FreeBlockFromHeader(long block)
        {
            WriteLongAt(block + BlockNext, HdrLong(HdrBlockFreeHead));
            SetHdrLong(HdrBlockFreeHead, block);
            SetHdrLong(HdrBlockFree, HdrLong(HdrBlockFree) + 1);
            SetHdrLong(HdrBlockUsed, HdrLong(HdrBlockUsed) - 1);
        }

        //=====================================================================
        // entry 缓冲区字段
        //=====================================================================

        private int BufHashCode
        {
            get { fixed (byte* p = _entryBuffer) return *(int*)(p + EntryHashCode); }
            set { fixed (byte* p = _entryBuffer) *(int*)(p + EntryHashCode) = value; }
        }

        private long BufNext
        {
            get { fixed (byte* p = _entryBuffer) return *(long*)(p + EntryNext); }
            set { fixed (byte* p = _entryBuffer) *(long*)(p + EntryNext) = value; }
        }

        private Value8 BufValue8
        {
            get { fixed (byte* p = _entryBuffer) return *(Value8*)(p + EntryValue8); }
            set { fixed (byte* p = _entryBuffer) *(Value8*)(p + EntryValue8) = value; }
        }

        private long BufDataHead
        {
            get { fixed (byte* p = _entryBuffer) return *(long*)(p + EntryDataHead); }
            set { fixed (byte* p = _entryBuffer) *(long*)(p + EntryDataHead) = value; }
        }

        private long BufDataLength
        {
            get { fixed (byte* p = _entryBuffer) return *(long*)(p + EntryDataLength); }
            set { fixed (byte* p = _entryBuffer) *(long*)(p + EntryDataLength) = value; }
        }

        private ulong BufKey
        {
            get { fixed (byte* p = _entryBuffer) return *(ulong*)(p + EntryKey); }
            set { fixed (byte* p = _entryBuffer) *(ulong*)(p + EntryKey) = value; }
        }

        /// <summary>
        /// 桶链上每个节点都要过一遍检查:
        /// 1. 偏移必须对齐, 并且落在已分配的槽位区间里 —— 否则就是把桶区、头部、甚至空洞里的字节当成 entry 读, 会读出伪造的数据;
        /// 2. 链长不能超过已分配的槽位数 —— 超了说明链里有环, for 循环会一直转下去。
        /// </summary>
        private void CheckChainNode(long entryOffset, long steps, long slotCount)
        {
            if (entryOffset < 0 || entryOffset % EntrySize != 0 || entryOffset >= slotCount * EntrySize)
                throw new InvalidDataException($"bucket 链指向了非法的 entry 偏移 {entryOffset}(已分配槽位数 {slotCount}): {SourceName}");
            if (steps > slotCount)
                throw new InvalidDataException($"bucket 链长度 {steps} 超过了已分配的槽位数 {slotCount}, 链里有环或者文件被改坏了: {SourceName}");
        }

        /// <summary>
        /// 一条数据链的长度不可能超过"至今一共分配出去的块数"(使用中 + 空闲)。
        /// 上限从头部缓冲区现取而不是从文件读 —— SetData 里边分配块边改缓冲区, 此刻文件里还是旧值。
        /// </summary>
        private void CheckBlockChainSteps(long steps)
        {
            long limit = HdrLong(HdrBlockUsed) + HdrLong(HdrBlockFree) + 1;
            if (steps > limit)
                throw new InvalidDataException($"数据块链长度 {steps} 超过了已分配的块数 {limit - 1}, 链里有环或者文件被改坏了: {SourceName}");
        }

        //=====================================================================
        // 查找 / 插入
        //=====================================================================

        /// <summary>按 key 找 entry, 返回 entry 偏移(相对 entriesStart), 找不到返回 -1</summary>
        private long FindEntryCore(ulong key)
        {
            LoadHeader();
            long bucketCount = HdrLong(HdrBucketCount);
            long entriesStart = HdrLong(HdrEntriesStart);
            long bucketsStart = HdrLong(HdrBucketsStart);
            long limit = HdrLong(HdrCount);
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            long bucketIndex = hashCode % bucketCount;
            long steps = 0;
            for (long i = ReadLongAt(bucketsStart + bucketIndex * 8L); i != None; i = BufNext)
            {
                CheckChainNode(i, ++steps, limit);
                ReadAt(entriesStart + i, _entryBuffer, EntrySize);
                if (BufHashCode != hashCode)
                    continue;
                if (_comparer.Equals(BufKey, key))
                    return i;
            }
            return None;
        }

        /// <summary>
        /// 确保 key 有对应的 entry, 返回它的偏移。
        /// 返回时缓冲区里留着这条 entry, 调用方可以直接改字段再自己落盘; 头部已经是最新的。
        /// 新建的 entry 会立刻落盘(否则头部计数和文件对不上)。
        /// </summary>
        private long GetOrCreateEntry(ulong key, out bool created, out long entriesStart, Value8 value = default)
        {
            LoadHeader();
            long bucketCount = HdrLong(HdrBucketCount);
            long bucketsStart = HdrLong(HdrBucketsStart);
            long capacity = HdrLong(HdrCapacity);
            long count = HdrLong(HdrCount);
            long freeCount = HdrLong(HdrFreeCount);
            long freeList = HdrLong(HdrFreeList);
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            long bucketIndex = hashCode % bucketCount;

            long steps = 0;
            for (long i = ReadLongAt(bucketsStart + bucketIndex * 8L); i != None; i = BufNext)
            {
                CheckChainNode(i, ++steps, count);
                ReadAt(HdrLong(HdrEntriesStart) + i, _entryBuffer, EntrySize);
                if (BufHashCode != hashCode)
                    continue;
                if (_comparer.Equals(BufKey, key))
                {
                    created = false;
                    entriesStart = HdrLong(HdrEntriesStart);
                    return i;
                }
            }

            long entryOffset;
            if (freeCount > 0)
            {
                entryOffset = freeList;
                ReadAt(HdrLong(HdrEntriesStart) + entryOffset, _entryBuffer, EntrySize);
                freeList = BufNext;
                freeCount--;
            }
            else
            {
                if (count == capacity)
                {
                    Resize(HashHelpers.ExpandPrime((int)count), count);
                    LoadHeader();
                    bucketCount = HdrLong(HdrBucketCount);
                    bucketsStart = HdrLong(HdrBucketsStart);
                    freeList = HdrLong(HdrFreeList);
                    bucketIndex = hashCode % bucketCount;
                }
                entryOffset = count * EntrySize;
                count++;
            }

            entriesStart = HdrLong(HdrEntriesStart);
            BufHashCode = hashCode;
            BufNext = ReadLongAt(bucketsStart + bucketIndex * 8L);
            BufValue8 = value;
            BufDataHead = None;
            BufDataLength = 0;
            BufKey = key;

            WriteAt(entriesStart + entryOffset, _entryBuffer, EntrySize);
            WriteLongAt(bucketsStart + bucketIndex * 8L, entryOffset);
            SetHdrLong(HdrCount, count);
            SetHdrLong(HdrFreeList, freeList);
            SetHdrLong(HdrFreeCount, freeCount);
            StoreHeader();
            created = true;
            return entryOffset;
        }

        /// <summary>
        /// 扩容: 在文件末尾分配一块更大的 entries+buckets, 把旧 entries 拷过去再重建桶链, 旧空间废弃。
        /// entry 偏移是相对 entriesStart 的, 所以搬完不用改任何指针, 只要更新头部。
        /// </summary>
        private void Resize(int newBucketCount, long usedSlots)
        {
            long newEntriesSize = (long)newBucketCount * EntrySize;
            long newBucketsSize = (long)newBucketCount * 8;

            long newEntriesStart = AllocFromHeader(newEntriesSize);
            long newBucketsStart = AllocFromHeader(newBucketsSize);

            CopyRange(HdrLong(HdrEntriesStart), newEntriesStart, usedSlots * EntrySize);
            FillBuckets(newBucketsStart, newBucketCount);

            for (long i = 0; i < usedSlots; i++)
            {
                long off = i * EntrySize;
                ReadAt(newEntriesStart + off, _entryBuffer, EntrySize);
                if (BufHashCode < 0)
                    continue;
                long bucketIndex = BufHashCode % newBucketCount;
                BufNext = ReadLongAt(newBucketsStart + bucketIndex * 8L);
                WriteAt(newEntriesStart + off, _entryBuffer, EntrySize);
                WriteLongAt(newBucketsStart + bucketIndex * 8L, off);
            }

            SetHdrLong(HdrBucketCount, newBucketCount);
            SetHdrLong(HdrCapacity, newBucketCount);
            SetHdrLong(HdrEntriesStart, newEntriesStart);
            SetHdrLong(HdrBucketsStart, newBucketsStart);
            StoreHeader();
        }

        /// <summary>分段搬字节。目标一定在源之后(都是往文件末尾追加), 不会重叠。</summary>
        private void CopyRange(long from, long to, long length)
        {
            if (length <= 0 || from == to)
                return;
            const int chunk = 64 * 1024;
            var buffer = new byte[chunk];
            long done = 0;
            while (done < length)
            {
                int n = (int)(length - done < chunk ? length - done : chunk);
                ReadAt(from + done, buffer, n);
                WriteAt(to + done, buffer, n);
                done += n;
            }
        }

        //=====================================================================
        // 8 字节内联值
        //=====================================================================

        private bool ContainsKey(ulong key)
        {
            ThrowIfDisposed();
            return FindEntryCore(key) != None;
        }

        //=====================================================================
        // 大数据通道 (1024 字节分块链)
        //=====================================================================

        private static long BlocksNeeded(long length) => length <= 0 ? 0 : (length + BlockPayloadSize - 1) / BlockPayloadSize;

        /// <summary>
        /// 按"链首块 + 字节数"把整条数据链读出来。
        /// head/length 由调用方在 <see cref="FindEntryCore"/> 命中之后<b>一次</b>取好(见 <see cref="TryGetValueCore{T}"/>),
        /// 这里不再查第二遍哈希表 —— 一次读操作只定位一遍 entry。
        /// length &lt;= 0 返回空数组。
        /// </summary>
        private byte[] ReadDataChain(long head, long length)
        {
            if (length <= 0)
                return Array.Empty<byte>();
            var result = new byte[length];
            long block = head;
            long done = 0;
            long steps = 0;
            while (done < length)
            {
                CheckBlockChainSteps(++steps);
                int n = (int)(length - done < BlockPayloadSize ? length - done : BlockPayloadSize);
                ReadAt(block + BlockHeaderSize, result, (int)done, n);
                done += n;
                block = ReadLongAt(block + BlockNext);
                if (done < length && block == None)
                    throw new InvalidDataException($"数据块链提前断了, 数据可能已损坏: {SourceName}");
            }
            return result;
        }

        /// <summary>
        /// 写数据链 + 8 字节槽, 一条 entry 只落盘一次。
        /// <b>调用前必须保证 entryOffset 那条 entry 已经在 _entryBuffer 里</b>(GetOrCreateEntry 留下的)。
        /// 长度变化会自动补块或砍块, 砍下来的块回到空闲链复用; 长度变小时尾部多余的块会被释放。
        /// </summary>
        private void SetDataCore(long entryOffset, long entriesStart, Value8 slot, byte[] data, int offset, int count)
        {
            long needed = BlocksNeeded(count);
            long have = BlocksNeeded(BufDataLength);
            long head = BufDataHead;

            if (have < needed)
            {
                // 先走到尾块
                long tail = head;
                long walk = 0;
                while (tail != None)
                {
                    CheckBlockChainSteps(++walk);
                    long next = ReadLongAt(tail + BlockNext);
                    if (next == None)
                        break;
                    tail = next;
                }
                for (long k = have; k < needed; k++)
                {
                    long block = AllocBlockFromHeader();
                    WriteLongAt(block + BlockNext, None);
                    if (tail == None)
                        head = block;
                    else
                        WriteLongAt(tail + BlockNext, block);
                    tail = block;
                }
            }
            else if (have > needed)
            {
                // 走到要保留的最后一块, 从它后面全部释放
                long cur = head;
                long prev = None;
                for (long k = 0; k < needed; k++)
                {
                    prev = cur;
                    cur = ReadLongAt(cur + BlockNext);
                }
                if (prev == None)
                    head = None;
                else
                    WriteLongAt(prev + BlockNext, None);

                long steps = 0;
                while (cur != None)
                {
                    CheckBlockChainSteps(++steps);
                    long next = ReadLongAt(cur + BlockNext);
                    FreeBlockFromHeader(cur);
                    cur = next;
                }
            }

            if (count > 0)
            {
                long block = head;
                long done = 0;
                long steps = 0;
                while (done < count)
                {
                    CheckBlockChainSteps(++steps);
                    int n = (int)(count - done < BlockPayloadSize ? count - done : BlockPayloadSize);
                    WriteAt(block + BlockHeaderSize, data, offset + (int)done, n);
                    done += n;
                    if (done < count)
                        block = ReadLongAt(block + BlockNext);
                }
            }

            BufValue8 = slot;
            BufDataHead = head;
            BufDataLength = count;
            WriteAt(entriesStart + entryOffset, _entryBuffer, EntrySize);
            StoreHeader();
        }

        /// <summary>把整条数据链上的块全部挂回空闲链</summary>
        private void FreeChain(long head)
        {
            long steps = 0;
            long cur = head;
            while (cur != None)
            {
                CheckBlockChainSteps(++steps);
                long next = ReadLongAt(cur + BlockNext);
                FreeBlockFromHeader(cur);
                cur = next;
            }
        }

        //=====================================================================
        // 删除 / 清空
        //=====================================================================

        private bool Remove(ulong key)
        {
            ThrowIfDisposed();
            LoadHeader();
            long bucketCount = HdrLong(HdrBucketCount);
            long entriesStart = HdrLong(HdrEntriesStart);
            long bucketsStart = HdrLong(HdrBucketsStart);
            long count = HdrLong(HdrCount);
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            long bucketIndex = hashCode % bucketCount;
            long prev = None;
            long steps = 0;

            for (long i = ReadLongAt(bucketsStart + bucketIndex * 8L); i != None; i = BufNext)
            {
                CheckChainNode(i, ++steps, count);
                ReadAt(entriesStart + i, _entryBuffer, EntrySize);
                if (BufHashCode != hashCode || !_comparer.Equals(BufKey, key))
                {
                    prev = i;
                    continue;
                }

                long next = BufNext;
                long dataHead = BufDataHead;

                if (prev == None)
                {
                    WriteLongAt(bucketsStart + bucketIndex * 8L, next);
                }
                else
                {
                    ReadAt(entriesStart + prev, _entryBuffer, EntrySize);
                    BufNext = next;
                    WriteAt(entriesStart + prev, _entryBuffer, EntrySize);
                    ReadAt(entriesStart + i, _entryBuffer, EntrySize);
                }

                FreeChain(dataHead);

                long freeList = HdrLong(HdrFreeList);
                BufHashCode = -1;
                BufNext = freeList;
                BufValue8 = default;
                BufDataHead = None;
                BufDataLength = 0;
                BufKey = default;
                WriteAt(entriesStart + i, _entryBuffer, EntrySize);

                SetHdrLong(HdrFreeList, i);
                SetHdrLong(HdrFreeCount, HdrLong(HdrFreeCount) + 1);
                StoreHeader();
                return true;
            }
            return false;
        }

        public void Clear()
        {
            ThrowIfDisposed();
            using (Guard()) ClearCore();
        }

        /// <summary>清空核心。调用方必须已经持有锁。</summary>
        private void ClearCore()
        {
            LoadHeader();
            long count = HdrLong(HdrCount);
            if (count == 0)
                return;

            long entriesStart = HdrLong(HdrEntriesStart);
            for (long i = 0; i < count; i++)
            {
                long off = i * EntrySize;
                ReadAt(entriesStart + off, _entryBuffer, EntrySize);
                if (BufHashCode < 0)
                    continue;
                FreeChain(BufDataHead);
            }

            FillBuckets(HdrLong(HdrBucketsStart), HdrLong(HdrBucketCount));
            SetHdrLong(HdrCount, 0);
            SetHdrLong(HdrFreeList, None);
            SetHdrLong(HdrFreeCount, 0);
            StoreHeader();
        }

        //=====================================================================
        // 收尾
        //=====================================================================

        /// <summary>把流缓冲区里的数据刷到磁盘。只影响别的进程能不能读到最新数据。</summary>
        public void Flush()
        {
            ThrowIfDisposed();
            using (Guard()) _stream.Flush();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(GetType().Name);
        }

        /// <summary>
        /// 关掉字典。注意<b>别跟正在进行的读写抢</b>: 别的线程还在用这个对象时 Dispose 是不支持的
        /// (标准 .NET 约定)。这里拿一下锁只是为了等正在跑的那次操作做完。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            using (Guard())
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _stream.Flush();
                }
            }
            if (_ownsStream)
                _stream.Dispose();
#if DISK_DICT_MULTI_PROCESS
            // 跨进程锁: 互斥体句柄是每个实例自己的, 要关掉(关句柄不等于放锁, 锁在 ExitLock 里已经放过了)
            var handle = _mutexHandle;
            _mutexHandle = IntPtr.Zero;
            if (handle != IntPtr.Zero)
                Win32Mutex.CloseHandle(handle);
#endif
        }

        /// <summary>字符串键换算成内部使用的 ulong 键(XXH64)</summary>
        public static ulong KeyOf(string key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            return key.CRCU64();
        }

        /// <summary>
        /// 写值。基础类型/枚举/DateTime 走 8 字节内联槽, 其余类型走 JSON + 大块数据。
        /// 写哪条通道会把另一条清掉, 保证读写一致。
        /// </summary>
        public void SetValue<T>(string key, T value)
        {
            ThrowIfDisposed();
            ulong k = KeyOf(key);
            if (IsSlotType<T>())
            {
                Value8 slot = ToSlot(value);
                using (Guard()) SetSlotCore(k, slot);
            }
            else
            {
                // JSON 序列化比写文件还慢, 放在锁外面做, 别白白占着跨进程门
                // 缩进写: 存档里的 JSON 用文本编辑器/StorageViewer 直接就能读 (紧凑 JSON 没空格没换行,
                // 一坨到底谁都读不动)。读回来完全一样 (反序列化不认缩进), 代价是数据块大约 +40% 体积。
                string json = Newtonsoft_X.Json.JsonConvert.SerializeObject(value, Newtonsoft_X.Json.Formatting.Indented);
                byte[] bytes = Utf8.GetBytes(json);
                using (Guard()) SetBlobCore(k, bytes);
            }
        }

        /// <summary>写 8 字节内联槽。调用方必须已经持有写锁。</summary>
        private void SetSlotCore(ulong k, Value8 slot)
        {
            long entryOffset = GetOrCreateEntry(k, out bool created, out long entriesStart, slot);
            if (created)
                return;                     // 新建的 entry 已经是 (槽值, 无数据链) 了

            // 缓冲区里留着的就是这条 entry, 直接看它有没有数据链, 不用再查一遍哈希表
            BufValue8 = slot;
            if (BufDataHead != None || BufDataLength != 0)
                SetDataCore(entryOffset, entriesStart, slot, Array.Empty<byte>(), 0, 0);  // 顺带清掉残留的大块数据
            else
                WriteAt(entriesStart + entryOffset, _entryBuffer, EntrySize);
        }

        /// <summary>写 JSON 大数据。调用方必须已经持有写锁。</summary>
        private void SetBlobCore(ulong k, byte[] bytes)
        {
            // 槽值传 default, 顺带把残留的小值槽清掉
            long entryOffset = GetOrCreateEntry(k, out _, out long entriesStart);
            SetDataCore(entryOffset, entriesStart, default, bytes, 0, bytes.Length);
        }

        /// <summary>
        /// 读值。键不存在、类型对不上、JSON 解析失败, 都返回 <paramref name="defaultValue"/>, 不抛异常。
        /// </summary>
        public T GetValue<T>(string key, T defaultValue = default)
        {
            return TryGetValue(key, out T value) ? value : defaultValue;
        }

        /// <summary>
        /// 按字符串键读值。键不存在、类型对不上、JSON 解析失败都返回 false, 并把 value 置成 default, 不抛异常。
        /// 走哪条通道由写入时的类型决定: 基础类型/枚举/DateTime 在 8 字节槽里, 其余在 JSON 数据链里。
        /// </summary>
        public bool TryGetValue<T>(string key, out T value)
        {
            ThrowIfDisposed();
            ulong k = KeyOf(key);
            using (Guard()) return TryGetValueCore(k, out value);
        }

        /// <summary>
        /// 读值核心。调用方必须已经持有锁。键不存在 / 类型对不上 / JSON 坏了都返回 false 并置 default。
        /// <para/>
        /// <b>整个读只查一次哈希表</b>: <see cref="FindEntryCore"/> 命中时那条 entry 就留在 <c>_entryBuffer</c> 里
        /// (Buf* 全是内存读, 不进系统调用), 所以这里一次把需要的字段(槽值 / 数据长度 / 链首块)拷到局部变量,
        /// 后面无论走 JSON 链还是内联槽都不再重新查找 —— 一次读的定位读从"头 + 桶 + entry 各两遍"降成一遍,
        /// 临界区(锁持有时间)也跟着短了一半。
        /// </summary>
        private bool TryGetValueCore<T>(ulong k, out T value)
        {
            value = default;
            if (FindEntryCore(k) == None)
                return false;                                 // 键不存在

            // 查找命中后 entry 就在缓冲区里: 一次取好, 后面不再查第二遍
            Value8 slot = BufValue8;
            long length = BufDataLength;
            long head = BufDataHead;

            if (length < 0)
                return false;                                 // 文件不自洽(崩溃残留), 与"键不存在"同样处理

            if (length > 0)
            {
                // 大块数据通道: JSON
                byte[] bytes = ReadDataChain(head, length);
                if (bytes == null || bytes.Length == 0)
                    return false;
                try
                {
                    value = Newtonsoft_X.Json.JsonConvert.DeserializeObject<T>(Utf8.GetString(bytes));
                    return true;
                }
                catch
                {
                    value = default;
                    return false;
                }
            }

            // 8 字节内联槽
            try
            {
                value = FromSlot<T>(slot);
                return true;
            }
            catch
            {
                value = default;
                return false;
            }
        }

        /// <summary>字符串键是否存在。注意键是 CRCU64 哈希, 内部不保存原始字符串。</summary>
        public bool HasKey(string key)
        {
            ThrowIfDisposed();
            ulong k = KeyOf(key);
            using (Guard()) return ContainsKey(k);
        }

        /// <summary>按字符串键删除, 值占的数据块会回收到空闲链。键不存在时静默什么都不做。</summary>
        public void DeleteKey(string key)
        {
            ThrowIfDisposed();
            ulong k = KeyOf(key);
            using (Guard()) Remove(k);
        }

        //=====================================================================
        // 通道判定与转换
        //=====================================================================

        /// <summary>
        /// 基础类型 / 枚举 / DateTime 走 8 字节内联槽, 其余(自定义结构体、类、string、decimal…)走大块数据。
        /// decimal 是 16 字节装不进槽, 所以也在大块那边。
        /// </summary>
        private static bool IsSlotType<T>()
        {
            Type type = typeof(T);
            if (type.IsEnum)
                return true;                                  // 枚举底层类型最大 8 字节
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean:
                case TypeCode.Char:
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.DateTime:
                    return true;
                default:
                    return false;
            }
        }

        private static Value8 ToSlot<T>(T value)
        {
            Type type = typeof(T);
            if (type.IsEnum)
            {
                // 底层是 ulong 的枚举可能超过 long 的范围, 分开处理
                return Enum.GetUnderlyingType(type) == typeof(ulong)
                    ? Value8.From(Convert.ToUInt64(value))
                    : Value8.From(Convert.ToInt64(value));
            }
            object boxed = value;
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean: return Value8.From((bool)boxed);
                case TypeCode.Char: return Value8.From((char)boxed);
                case TypeCode.SByte: return Value8.From((sbyte)boxed);
                case TypeCode.Byte: return Value8.From((byte)boxed);
                case TypeCode.Int16: return Value8.From((short)boxed);
                case TypeCode.UInt16: return Value8.From((ushort)boxed);
                case TypeCode.Int32: return Value8.From((int)boxed);
                case TypeCode.UInt32: return Value8.From((uint)boxed);
                case TypeCode.Int64: return Value8.From((long)boxed);
                case TypeCode.UInt64: return Value8.From((ulong)boxed);
                case TypeCode.Single: return Value8.From((float)boxed);
                case TypeCode.Double: return Value8.From((double)boxed);
                case TypeCode.DateTime: return Value8.From((DateTime)boxed);
                default: throw new NotSupportedException($"类型 {type.Name} 放不进 8 字节槽!");
            }
        }

        private static T FromSlot<T>(Value8 value)
        {
            Type type = typeof(T);
            if (type.IsEnum)
            {
                return Enum.GetUnderlyingType(type) == typeof(ulong)
                    ? (T)Enum.ToObject(type, value.ULong)
                    : (T)Enum.ToObject(type, value.Long);
            }
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean: return (T)(object)value.Bool;
                case TypeCode.Char: return (T)(object)value.Char;
                case TypeCode.SByte: return (T)(object)value.SByte;
                case TypeCode.Byte: return (T)(object)value.Byte;
                case TypeCode.Int16: return (T)(object)value.Short;
                case TypeCode.UInt16: return (T)(object)value.UShort;
                case TypeCode.Int32: return (T)(object)value.Int;
                case TypeCode.UInt32: return (T)(object)value.UInt;
                case TypeCode.Int64: return (T)(object)value.Long;
                case TypeCode.UInt64: return (T)(object)value.ULong;
                case TypeCode.Single: return (T)(object)value.Float;
                case TypeCode.Double: return (T)(object)value.Double;
                case TypeCode.DateTime: return (T)(object)value.DateTime;
                default: throw new NotSupportedException($"类型 {type.Name} 不在 8 字节槽里!");
            }
        }
    }
}
