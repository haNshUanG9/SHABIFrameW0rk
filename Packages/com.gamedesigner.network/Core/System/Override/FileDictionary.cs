using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;

namespace Net.System
{
    /// <summary>
    /// 文件字典: buckets 与 entries 全部存放在文件流里面, 运行内存只保留定长的读写缓冲区, 不缓存任何字典状态。
    /// bucket 与 next 存的都是 entry 在文件中的字节偏移(相对 entries 区起始), 相当于 C 的指针, 而不是内存数组下标。
    /// <para/>
    /// 桶数 / 容量 / 已用槽位数 / 空闲链 / 空闲数这些字段全部实时从文件头读取, 每次访问都是现读现用,
    /// 所以外部改了文件也能立刻反映出来。类里只有 <see cref="_stream"/>、比较器和几个读写缓冲区, 缓冲区每次读操作都会被覆盖, 不留状态。
    /// <para/>
    /// 文件布局:
    /// <code>
    /// [0, HeaderSize)                              头部
    /// [HeaderSize, HeaderSize + 容量 * EntrySize)  entries 区, 定长记录
    /// [上面之后, + 桶数 * 4)                        buckets 区, 每个 int 是一个 entry 偏移, -1 表示空
    /// </code>
    /// entries 区固定紧跟在头部后面, 所以扩容时 entry 的偏移量不会变, 只需要把 buckets 区整体往后搬一次。
    /// <para/>
    /// entry 记录布局(偏移都是相对 entries 区起始):
    /// <code>
    /// [0, 4)   hashCode, &gt;= 0 表示占用, -1 表示已删除
    /// [4, 8)   next, 同一个桶内下一个 entry 的偏移, -1 表示链尾
    /// [8, ...) key
    /// [对齐后)  value
    /// </code>
    /// key/value 的起始偏移都按 8 字节对齐, 保证用指针直接读写时不会出现非对齐访问。
    /// 8 字节够覆盖所有普通类型(int/long/double/指针/普通结构体)。
    /// 只有 SIMD 向量类型(Vector128/Vector256, 对齐要求 16/32)会落在非 16 对齐的位置 ——
    /// x64 和 ARM64 对普通内存的未对齐 SIMD 存取是合法的, 实测也能正常工作,
    /// 但如果哪天要跑在不允许未对齐存取的平台上, 得先把这里的对齐改掉。
    /// <para/>
    /// TKey / TValue 必须是定长非托管类型(unmanaged), 按内存布局直接读写, 不做序列化。
    /// <para/>
    /// <b>比较器是 schema 的一部分</b>: 文件里存的是 comparer.GetHashCode(key) 算出来的哈希码, 桶位置也由它决定。
    /// 拿一个不同的比较器来打开同一个文件, Count 和遍历都正常, 但所有键都落在错误的桶里,
    /// 结果就是 "Count 说有 1000 项, 但一个键都查不到"。所以写入时传了 comparer, 之后打开必须传同一个。
    /// 另外编译器生成的比较器(闭包/匿名类型)类型名可能随构建变化, 建议用带名字的顶层类。
    /// <para/>
    /// 完全非线程安全: 连多个线程同时**只读**都不行。查找共用同一份 <see cref="_entryBuffer"/> 和
    /// <see cref="_stream"/>.Position, 并发读会互相踩缓冲区, 读出彼此的数据。要并发请在外面自己加锁。
    /// path 版构造函数用 FileShare.Read 开文件, 所以同一个文件同时只能有一个 FileDictionary 写入者;
    /// 需要多个只读实例共存的话, 自己按 FileShare.ReadWrite 开好 FileStream 再走 stream 版构造函数。
    /// <para/>
    /// 没有崩溃一致性: 写到一半断电/被杀进程会留下不自洽的文件(虽然有头部校验, 但校验不覆盖桶链和 entry)。
    /// </summary>
    /// <typeparam name="TKey">键类型, 必须是定长非托管类型</typeparam>
    /// <typeparam name="TValue">值类型, 必须是定长非托管类型</typeparam>
    public unsafe class FileDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, ICollection<KeyValuePair<TKey, TValue>>, IReadOnlyCollection<KeyValuePair<TKey, TValue>>, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable, IDisposable where TKey : unmanaged where TValue : unmanaged
    {
        /// <summary>文件头魔数, ASCII 的 "FILE"</summary>
        public const int Magic = 0x46494C45;
        /// <summary>文件格式版本</summary>
        public const int FileVersion = 1;
        /// <summary>文件头长度</summary>
        public const int HeaderSize = 32;
        /// <summary>entries 区在文件中的起始位置</summary>
        public const int EntriesStart = HeaderSize;
        /// <summary>默认文件流缓冲区大小</summary>
        public const int DefaultBufferSize = 4096;

        // ---- 头部字段偏移 ----
        private const int HdrMagic = 0;
        private const int HdrVersion = 4;
        private const int HdrBucketCount = 8;
        private const int HdrCount = 12;       // entry 槽位的高水位线(含已删除的槽位)
        private const int HdrFreeList = 16;    // 空闲链头 entry 偏移, -1 表示没有
        private const int HdrFreeCount = 20;   // 空闲链上的 entry 数量
        private const int HdrCapacity = 24;    // entry 槽位总数
        private const int HdrTypeSize = 28;    // 键值类型的指纹(类型名哈希), 用来校验打开文件的类型是否匹配

        // ---- entry 字段偏移(相对 entries 区起始) ----
        private const int EntryHashCodeOffset = 0;
        private const int EntryNextOffset = 4;
        private const int EntryKeyOffset = 8;

        private static readonly int KeySize = sizeof(TKey);
        private static readonly int ValueSize = sizeof(TValue);
        private static readonly int EntryValueOffset = EntryKeyOffset + Align8(KeySize);
        /// <summary>单个 entry 记录的字节长度, 也就是 entry 偏移量的步长</summary>
        public static readonly int EntrySize = EntryValueOffset + Align8(ValueSize);

        /// <summary>底层存储流。可以由构造函数自己开(见 path 构造函数), 也可以由调用方传进来</summary>
        private readonly Stream _stream;
        /// <summary>流是不是构造函数自己开出来的 —— 不是自己开的, Dispose 时就不关, 免得把调用方的流关掉</summary>
        private readonly bool _ownsStream;
        /// <summary>本字典的数据在整个流里的起始位置。区域内的所有偏移都是相对它算的, 默认 0</summary>
        private readonly long _baseOffset;
        private readonly IEqualityComparer<TKey> _comparer;
        private readonly byte[] _headerBuffer = new byte[HeaderSize];
        private readonly byte[] _entryBuffer = new byte[EntrySize];
        private readonly byte[] _intBuffer = new byte[4];
        private bool _disposed;

        /// <summary>文件路径</summary>
        public string FilePath { get; }

        /// <summary>实际存放的键值对数量, 实时从文件头读</summary>
        public int Count => ReadIntAt(HdrCount) - ReadIntAt(HdrFreeCount);

        /// <summary>entry 槽位总数, 实时从文件头读</summary>
        public int Capacity => ReadIntAt(HdrCapacity);

        /// <summary>哈希桶数量, 实时从文件头读</summary>
        public int BucketCount => ReadIntAt(HdrBucketCount);

        /// <summary>entry 槽位的高水位线(含已删除的槽位), 实时从文件头读</summary>
        public int UsedSlotCount => ReadIntAt(HdrCount);

        /// <summary>空闲链上的 entry 数量, 实时从文件头读</summary>
        public int FreeCount => ReadIntAt(HdrFreeCount);

        /// <summary>空闲链头的 entry 偏移, -1 表示没有, 实时从文件头读</summary>
        public int FreeListHead => ReadIntAt(HdrFreeList);

        /// <summary>buckets 区的文件起始位置 = 头部 + 容量 * EntrySize, 由文件头里的容量实时算出来</summary>
        public long BucketsStart => EntriesStart + (long)Capacity * EntrySize;

        /// <summary>entries 区的文件长度 = 高水位线 * EntrySize</summary>
        public long UsedSlotsEnd => EntriesStart + (long)UsedSlotCount * EntrySize;

        /// <summary>本表占用的字节数 = 头部 + entries 区 + buckets 区。baseOffset 为 0 时它就等于文件长度</summary>
        public long FileLength => EntriesStart + (long)Capacity * EntrySize + (long)BucketCount * 4;

        /// <summary>从 baseOffset 到流末尾还有多少字节。容器模式下这里面还包含排在后面的表, 所以只在内部判断用</summary>
        private long AvailableLength => _stream.Length - _baseOffset;

        /// <summary>本字典的数据在整个流里的起始位置</summary>
        public long BaseOffset => _baseOffset;

        /// <summary>流是不是构造函数自己开出来的。true 表示 Dispose 时会连流一起关掉</summary>
        public bool OwnsStream => _ownsStream;

        public IEqualityComparer<TKey> Comparer => _comparer;

        /// <summary>
        /// 打开(或创建)一个文件字典。文件已存在且是合法的文件字典时直接加载, 否则按 capacity 新建。
        /// 流由本对象自己开关, Dispose 时会关掉。
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <param name="capacity">新建时的初始容量, 已存在的文件会忽略该参数</param>
        /// <param name="comparer">键比较器, 为空时按 TKey 取默认比较器。
        /// <b>它决定了文件里存的哈希码, 属于 schema 的一部分</b> —— 写入时传了什么, 之后每次打开都要传同一个,
        /// 否则键会散落到错误的桶里, 表现为 Count 正常但一个键都查不到。</param>
        /// <param name="bufferSize">FileStream 缓冲区大小</param>
        public FileDictionary(string path, int capacity = 1, IEqualityComparer<TKey> comparer = null, int bufferSize = DefaultBufferSize)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentNullException(nameof(path));
            if (capacity < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量不能为负数!");
            if (bufferSize <= 0)
                bufferSize = DefaultBufferSize;

            FilePath = path;
            _comparer = comparer ?? EqualityComparer2<TKey>.CreateDefaultEqualityComparer();

            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            bool existed = File.Exists(path);
            _stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, bufferSize);
            _ownsStream = true;
            _baseOffset = 0;
            try
            {
                Open(capacity);
            }
            catch
            {
                // 失败不能把句柄漏在这, 否则文件一直被占着删不掉;
                // 新建的文件还要顺手删掉, 别留下一个空壳
                _stream.Dispose();
                if (!existed)
                {
                    try { File.Delete(path); } catch { }
                }
                throw;
            }
        }

        /// <summary>
        /// 用一个调用方提供的流建文件字典。适合这几种场景:
        /// 自己控制 FileShare(比如用 FileShare.ReadWrite 让多个只读实例共存)、
        /// 用 MemoryStream 做测试、或者把多个字典打包进同一个容器文件(配合 baseOffset)。
        /// <para/>
        /// 流必须可读、可定位。只读流也行(纯查询场景), 但那样只能读, 一写流自己会抛 NotSupportedException。
        /// 同一个流同时只能有一个 FileDictionary 在写。
        /// 注意 <b>leaveOpen 默认是 false</b> —— 和 StreamReader/BinaryWriter 一样, Dispose 时会把流也关掉;
        /// 想留着流自己管就传 leaveOpen: true。
        /// </summary>
        /// <param name="stream">底层存储流, 必须可读可 Seek</param>
        /// <param name="capacity">新建时的初始容量, 流里已经有合法数据时忽略该参数</param>
        /// <param name="comparer">键比较器, 含义同 path 版本的构造函数</param>
        /// <param name="leaveOpen">true 表示 Dispose 时不关流, 由调用方自己负责关</param>
        /// <param name="baseOffset">本字典的数据在流里的起始位置, 默认 0(整个流就是本字典)。
        /// 要往一个容器文件里塞多个字典, 就给每个字典传不同的 baseOffset, 自己算好不重叠。
        /// <b>注意扩容</b>: 表越用越长时会往 baseOffset 之后继续占地方, 会盖到后面的表上 ——
        /// 所以要给每张表预留足够的容量(建表时 capacity 给大点), 或者把表按 offset 从后往前排。
        /// 区域长度不足 32 字节、或者整块区域全零(预先 SetLength 出来的空间), 都会被当成新表来建。</param>
        public FileDictionary(Stream stream, int capacity = 1, IEqualityComparer<TKey> comparer = null, bool leaveOpen = false, long baseOffset = 0)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            if (!stream.CanRead)
                throw new ArgumentException("流必须可读!", nameof(stream));
            if (!stream.CanSeek)
                throw new ArgumentException("流必须可定位(Seek), 不支持 Seek 的流用不了!", nameof(stream));
            // 只读流是允许的: 可以拿来做纯查询。真要写的时候流自己会抛 NotSupportedException,
            // 所以这里不预先拦, 免得把只读用例堵死。
            if (capacity < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量不能为负数!");
            if (baseOffset < 0)
                throw new ArgumentOutOfRangeException(nameof(baseOffset), "基偏移不能为负数!");
            if (baseOffset > stream.Length)
                throw new ArgumentOutOfRangeException(nameof(baseOffset), $"基偏移 {baseOffset} 超过了流的长度 {stream.Length}!");

            _stream = stream;
            _ownsStream = !leaveOpen;
            _baseOffset = baseOffset;
            _comparer = comparer ?? EqualityComparer2<TKey>.CreateDefaultEqualityComparer();
            FilePath = (stream as FileStream)?.Name;   // 内存流之类没有路径, 出错信息里就只显示流类型

            try
            {
                Open(capacity);
            }
            catch
            {
                // 不是自己开的流就别关, 留给调用方处理
                if (_ownsStream)
                    _stream.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 判断这块区域是新建还是加载:
        /// 1. 长度不够一个头部 -> 新建;
        /// 2. 魔数为 0(整块区域全零, 典型是容器文件里预先 SetLength 出来的空间) -> 新建。
        /// 魔数 0 不可能是合法的文件字典, 所以这个判断是安全的; 反过来, 如果真把一块已有数据的头部抹成 0,
        /// 那 count / 容量 / 桶数这些元信息全没了, 本来也恢复不了, 这里当成新表建掉。
        /// </summary>
        private void Open(int capacity)
        {
            if (AvailableLength >= HeaderSize && ReadIntAt(HdrMagic) != 0)
                ValidateHeader();
            else
                Initialize(capacity);
        }

        /// <summary>
        /// 把流拉长到至少这么长。只增长不缩短 —— 容器模式下这个区域的前后可能还有别的表,
        /// 用 SetLength 精确设长会把别人截掉。
        /// </summary>
        private void EnsureLength(long neededLength)
        {
            if (_stream.Length < neededLength)
                _stream.SetLength(neededLength);
        }

        /// <summary>出错信息里用的名字, 没路径的流就用流类型名</summary>
        private string SourceName => FilePath ?? ("<" + _stream.GetType().Name + ">");

        /// <summary>
        /// 按容量建表: 桶数与 entry 槽位数保持一致(和 FastDictionary 一样), buckets 区排在 entries 区后面。
        /// </summary>
        private void Initialize(int capacity)
        {
            int bucketCount = HashHelpers.GetPrime(capacity < 1 ? 1 : capacity);
            CheckCapacityLimit(bucketCount);
            long bucketsStart = EntriesStart + (long)bucketCount * EntrySize;

            EnsureLength(_baseOffset + bucketsStart + (long)bucketCount * 4);
            // 头部整块拼好一次写进去
            SetHeaderInt(HdrMagic, Magic);
            SetHeaderInt(HdrVersion, FileVersion);
            SetHeaderInt(HdrBucketCount, bucketCount);
            SetHeaderInt(HdrCount, 0);
            SetHeaderInt(HdrFreeList, -1);
            SetHeaderInt(HdrFreeCount, 0);
            SetHeaderInt(HdrCapacity, bucketCount);
            SetHeaderInt(HdrTypeSize, GetTypeSizeMarker());
            WriteAt(0, _headerBuffer, 0, HeaderSize);
            FillBuckets(-1, bucketsStart, bucketCount);
        }

        /// <summary>校验文件头, 类型/版本对不上直接抛异常, 而不是读出垃圾数据</summary>
        private void ValidateHeader()
        {
            ReadHeader(out int bucketCount, out int count, out int freeCount, out int capacity, out int typeSize);
            int freeList = GetHeaderInt(HdrFreeList);   // ReadHeader 已经把头部读进缓冲区了
            int magic = ReadIntAt(HdrMagic);
            int version = ReadIntAt(HdrVersion);
            if (magic != Magic)
                throw new InvalidDataException($"文件不是文件字典格式: {SourceName}");
            if (version != FileVersion)
                throw new InvalidDataException($"文件字典版本不匹配, 文件版本={version}, 当前版本={FileVersion}: {SourceName}");
            if (typeSize != GetTypeSizeMarker())
                throw new InvalidDataException($"文件字典的键值类型不匹配, 期望 {typeof(TKey).FullName}/{typeof(TValue).FullName}({KeySize}+{ValueSize} 字节), 文件里是另一个类型组合: {SourceName}");
            if (capacity <= 0 || bucketCount <= 0 || count < 0 || count > capacity || freeCount < 0 || freeCount > count)
                throw new InvalidDataException($"文件字典头部数据非法: {SourceName}");
            // 桶数和容量是一直保持相等的, 不相等说明头部被动过
            if (bucketCount != capacity)
                throw new InvalidDataException($"文件字典桶数 {bucketCount} 与容量 {capacity} 不相等, 头部已损坏: {SourceName}");
            // 空闲链头必须和空闲数对得上, 否则插入时会拿 -1 当偏移去读写, 直接把头部冲掉
            if (freeCount == 0 ? freeList != -1
                               : freeList < 0 || freeList % EntrySize != 0 || freeList >= (long)count * EntrySize)
                throw new InvalidDataException($"文件字典空闲链头非法, freeCount={freeCount}, freeList={freeList}: {SourceName}");
            // 文件被截断过的话, 后面读 entry 会读到文件尾, 这里提前拦掉
            long needLength = EntriesStart + (long)capacity * EntrySize + (long)bucketCount * 4;
            if (AvailableLength < needLength)
                throw new InvalidDataException($"文件字典被截断了, 长度 {_stream.Length} 不够 {needLength}: {SourceName}");
        }

        /// <summary>
        /// 键值类型的指纹。只比 sizeof 是不够的: int / uint / float 都是 4 字节, 光看大小会把
        /// FileDictionary&lt;int,long&gt; 和 FileDictionary&lt;float,long&gt; 认成同一个文件, 读出来全是垃圾键。
        /// 所以把类型名也揉进来。改类型名(比如给结构体改名)会让旧文件失效, 这是故意的。
        /// </summary>
        private static int GetTypeSizeMarker()
        {
            return (TypeMarker(typeof(TKey)) * 397) ^ TypeMarker(typeof(TValue));
        }

        private static int TypeMarker(Type type)
        {
            string name = type.FullName ?? type.Name;
            int hash = 17;
            for (int i = 0; i < name.Length; i++)
                hash = hash * 31 + name[i];
            return hash;
        }

        /// <summary>
        /// entry 偏移是用 int 存的(偏移量本身也是文件里 bucket/next 的存储类型), 所以 entries 区不能超过 2GB。
        /// 与其让偏移量悄悄溢出把文件写坏, 不如提前报错。
        /// </summary>
        private static void CheckCapacityLimit(int capacity)
        {
            if ((long)capacity * EntrySize > int.MaxValue)
                throw new NotSupportedException($"容量 {capacity} 乘上 EntrySize {EntrySize} 超过了 {int.MaxValue}, entry 偏移用 int 存不下, 请换更小的键值类型!");
        }

        //=====================================================================
        // 文件读写原语
        //=====================================================================

        private static int Align8(int value)
        {
            return (value + 7) & ~7;
        }

        // 下面这些 position 都是"区域内的相对位置", 真正落到流上的位置要加上 _baseOffset

        private void ReadAt(long position, byte[] buffer, int count)
        {
            _stream.Position = _baseOffset + position;
            int read = 0;
            while (read < count)
            {
                int n = _stream.Read(buffer, read, count - read);
                if (n <= 0)
                    throw new EndOfStreamException($"文件读取失败, 位置={position}, 数据可能已损坏: {SourceName}");
                read += n;
            }
        }

        private void WriteAt(long position, byte[] buffer, int count)
        {
            _stream.Position = _baseOffset + position;
            _stream.Write(buffer, 0, count);
        }

        private void WriteAt(long position, byte[] buffer, int bufferOffset, int count)
        {
            _stream.Position = _baseOffset + position;
            _stream.Write(buffer, bufferOffset, count);
        }

        /// <summary>读头部缓冲区里的一个字段。只有在刚调过 ReadHeader 之后才有效</summary>
        private int GetHeaderInt(int offset)
        {
            fixed (byte* p = _headerBuffer)
                return *(int*)(p + offset);
        }

        /// <summary>改头部缓冲区里的一个字段(不写盘), 配合 WriteAt 一次性落盘</summary>
        private void SetHeaderInt(int offset, int value)
        {
            fixed (byte* p = _headerBuffer)
                *(int*)(p + offset) = value;
        }

        private int ReadIntAt(long position)
        {
            ReadAt(position, _intBuffer, 4);
            fixed (byte* p = _intBuffer)
                return *(int*)p;
        }

        private void WriteIntAt(long position, int value)
        {
            fixed (byte* p = _intBuffer)
                *(int*)p = value;
            WriteAt(position, _intBuffer, 4);
        }

        /// <summary>一次性把头部几个字段读出来, 结果只在一次操作内使用, 不做任何缓存</summary>
        private void ReadHeader(out int bucketCount, out int count, out int freeCount, out int capacity, out int typeSize)
        {
            ReadAt(0, _headerBuffer, HeaderSize);
            fixed (byte* p = _headerBuffer)
            {
                bucketCount = *(int*)(p + HdrBucketCount);
                count = *(int*)(p + HdrCount);
                freeCount = *(int*)(p + HdrFreeCount);
                capacity = *(int*)(p + HdrCapacity);
                typeSize = *(int*)(p + HdrTypeSize);
            }
        }

        //=====================================================================
        // entry / bucket 指针访问
        //=====================================================================

        /// <summary>entry 偏移换算成真实文件位置</summary>
        public static long GetEntryPosition(int entryOffset)
        {
            return EntriesStart + entryOffset;
        }

        /// <summary>把 entry 读进公共缓冲区</summary>
        private void LoadEntry(int entryOffset)
        {
            ReadAt(EntriesStart + entryOffset, _entryBuffer, EntrySize);
        }

        /// <summary>把公共缓冲区写回 entry</summary>
        private void StoreEntry(int entryOffset)
        {
            WriteAt(EntriesStart + entryOffset, _entryBuffer, EntrySize);
        }

        private int BufferHashCode
        {
            get { fixed (byte* p = _entryBuffer) return *(int*)(p + EntryHashCodeOffset); }
            set { fixed (byte* p = _entryBuffer) *(int*)(p + EntryHashCodeOffset) = value; }
        }

        private int BufferNext
        {
            get { fixed (byte* p = _entryBuffer) return *(int*)(p + EntryNextOffset); }
            set { fixed (byte* p = _entryBuffer) *(int*)(p + EntryNextOffset) = value; }
        }

        private TKey BufferKey
        {
            get { fixed (byte* p = _entryBuffer) return *(TKey*)(p + EntryKeyOffset); }
            set { fixed (byte* p = _entryBuffer) *(TKey*)(p + EntryKeyOffset) = value; }
        }

        private TValue BufferValue
        {
            get { fixed (byte* p = _entryBuffer) return *(TValue*)(p + EntryValueOffset); }
            set { fixed (byte* p = _entryBuffer) *(TValue*)(p + EntryValueOffset) = value; }
        }

        private int ReadBucket(long bucketsStart, int bucketIndex)
        {
            return ReadIntAt(bucketsStart + bucketIndex * 4L);
        }

        private void WriteBucket(long bucketsStart, int bucketIndex, int entryOffset)
        {
            WriteIntAt(bucketsStart + bucketIndex * 4L, entryOffset);
        }

        /// <summary>把 buckets 全部填成同一个值</summary>
        private void FillBuckets(int value, long bucketsStart, int bucketCount)
        {
            const int chunk = 512;
            var buffer = new byte[chunk * 4];
            fixed (byte* p = buffer)
            {
                var q = (int*)p;
                for (int i = 0; i < chunk; i++)
                    q[i] = value;
            }
            _stream.Position = _baseOffset + bucketsStart;
            int remaining = bucketCount;
            while (remaining > 0)
            {
                int n = remaining < chunk ? remaining : chunk;
                _stream.Write(buffer, 0, n * 4);
                remaining -= n;
            }
        }

        //=====================================================================
        // 查找 / 插入 / 删除
        //=====================================================================

        /// <summary>
        /// 按 key 找 entry, 返回 entry 偏移, 找不到返回 -1。
        /// 头部只读一次, 桶数和容量一起拿出来, 省掉一次多余的定位。
        /// 命中时公共缓冲区里留着的就是那条 entry, 调用方可以直接读 BufferKey / BufferValue, 不用再 LoadEntry 一次。
        /// </summary>
        private int FindEntryCore(TKey key, out int bucketCount, out int capacity)
        {
            ReadHeader(out bucketCount, out _, out _, out capacity, out _);
            long bucketsStart = EntriesStart + (long)capacity * EntrySize;
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            int bucketIndex = hashCode % bucketCount;
            int limit = GetHeaderInt(HdrCount);
            int steps = 0;
            // i = BufferNext 依赖循环体最后一次 LoadEntry 的结果, 链上每个 entry 只读一次
            for (int i = ReadBucket(bucketsStart, bucketIndex); i >= 0; i = BufferNext)
            {
                CheckChainNode(i, ++steps, limit);
                LoadEntry(i);
                if (BufferHashCode != hashCode)
                    continue;
                if (_comparer.Equals(BufferKey, key))
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// 桶链上每个节点都要过一遍检查:
        /// 1. 偏移必须对齐, 并且落在已分配的槽位区间里 —— 否则就是把桶区、头部、甚至空洞里的字节当成 entry 读, 会读出伪造的数据;
        /// 2. 链长不能超过已分配的槽位数 —— 超了说明链里有环, 会被 for 循环一直转下去。
        /// 这两种都是文件被写坏 / 有人在并发用的症状, 直接报错, 因为死循环和静默返回垃圾数据都比异常难查。
        /// </summary>
        private void CheckChainNode(int entryOffset, int steps, int slotCount)
        {
            if (entryOffset < 0 || entryOffset % EntrySize != 0 || entryOffset >= (long)slotCount * EntrySize)
                throw new InvalidDataException($"bucket 链指向了非法的 entry 偏移 {entryOffset}(已分配槽位数 {slotCount}): {SourceName}");
            if (steps > slotCount)
                throw new InvalidDataException($"bucket 链长度 {steps} 超过了已分配的槽位数 {slotCount}, 链里有环或者文件被改坏了: {SourceName}");
        }

        /// <summary>按 key 找 entry, 返回 entry 偏移, 找不到返回 -1</summary>
        public int FindEntry(TKey key)
        {
            ThrowIfDisposed();
            return FindEntryCore(key, out _, out _);
        }

        private bool Insert(TKey key, TValue value, bool hasKeyThrow, bool replace, out TValue oldValue, out int entryOffset)
        {
            ThrowIfDisposed();
            ReadHeader(out int bucketCount, out int count, out int freeCount, out int capacity, out _);
            long bucketsStart = EntriesStart + (long)capacity * EntrySize;
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            int bucketIndex = hashCode % bucketCount;
            int steps = 0;
            for (int i = ReadBucket(bucketsStart, bucketIndex); i >= 0; i = BufferNext)
            {
                CheckChainNode(i, ++steps, count);
                LoadEntry(i);
                if (BufferHashCode != hashCode)
                    continue;
                if (!_comparer.Equals(BufferKey, key))
                    continue;
                if (hasKeyThrow)
                    throw new Exception($"已经有{key}键存在!, 添加失败!");
                oldValue = BufferValue;
                if (replace)
                {
                    BufferValue = value;
                    StoreEntry(i);
                }
                entryOffset = i;
                return false;
            }
            // _headerBuffer 是上面 ReadHeader 读进来的, 直接取, 省一次定位
            int freeList = GetHeaderInt(HdrFreeList);
            if (freeCount > 0)
            {
                entryOffset = freeList;
                LoadEntry(entryOffset);
                freeList = BufferNext;
                freeCount--;
            }
            else
            {
                if (count == capacity)
                {
                    Resize(HashHelpers.ExpandPrime(count), count);
                    bucketCount = BucketCount;
                    capacity = Capacity;
                    bucketsStart = EntriesStart + (long)capacity * EntrySize;
                    bucketIndex = hashCode % bucketCount;
                }
                entryOffset = count * EntrySize;
                count++;
            }
            BufferHashCode = hashCode;
            BufferNext = ReadBucket(bucketsStart, bucketIndex);
            BufferKey = key;
            BufferValue = value;
            StoreEntry(entryOffset);
            WriteBucket(bucketsStart, bucketIndex, entryOffset);
            // count / freeList / freeCount 在头部是连续的 12 字节, 一次写完
            SetHeaderInt(HdrCount, count);
            SetHeaderInt(HdrFreeList, freeList);
            SetHeaderInt(HdrFreeCount, freeCount);
            WriteAt(HdrCount, _headerBuffer, HdrCount, 12);
            oldValue = default;
            return true;
        }

        /// <summary>
        /// 扩容: entry 区固定在文件头之后, 偏移量不变, 所以只需要把 buckets 区整体往后搬到新位置,
        /// 再把所有 entry 重新挂一遍链。键值都是定长非托管类型, 哈希码是稳定的, 所以不重新计算哈希码。
        /// </summary>
        private void Resize(int newBucketCount, int usedSlots)
        {
            CheckCapacityLimit(newBucketCount);
            ReadHeader(out int oldBucketCount, out _, out _, out int oldCapacity, out _);
            long oldBucketsStart = EntriesStart + (long)oldCapacity * EntrySize;
            long newBucketsStart = EntriesStart + (long)newBucketCount * EntrySize;

            EnsureLength(_baseOffset + newBucketsStart + (long)newBucketCount * 4);
            MoveBucketsForward(oldBucketsStart, newBucketsStart, (long)oldBucketCount * 4);

            // _headerBuffer 是上面 ReadHeader 读进来的, 只有这两个字段变了, 整块写回去
            SetHeaderInt(HdrBucketCount, newBucketCount);
            SetHeaderInt(HdrCapacity, newBucketCount);
            WriteAt(0, _headerBuffer, 0, HeaderSize);

            FillBuckets(-1, newBucketsStart, newBucketCount);
            for (int i = 0; i < usedSlots; i++)
            {
                int entryOffset = i * EntrySize;
                LoadEntry(entryOffset);
                if (BufferHashCode < 0)
                    continue;
                int bucketIndex = BufferHashCode % newBucketCount;
                BufferNext = ReadBucket(newBucketsStart, bucketIndex);
                StoreEntry(entryOffset);
                WriteBucket(newBucketsStart, bucketIndex, entryOffset);
            }
        }

        /// <summary>把 buckets 区往后搬, 目标位置在后面, 所以从尾部倒着搬, 支持两块区域重叠。</summary>
        private void MoveBucketsForward(long from, long to, long length)
        {
            if (length <= 0 || from == to)
                return;
            const int chunk = 4096;
            var buffer = new byte[chunk];
            long remaining = length;
            while (remaining > 0)
            {
                int n = remaining < chunk ? (int)remaining : chunk;
                remaining -= n;
                ReadAt(from + remaining, buffer, n);
                WriteAt(to + remaining, buffer, n);
            }
        }

        public bool Remove(TKey key)
        {
            return TryRemove(key, out _);
        }

        public bool TryRemove(TKey key, out TValue value)
        {
            ThrowIfDisposed();
            ReadHeader(out int bucketCount, out int slotCount, out int freeCount, out int capacity, out _);
            long bucketsStart = EntriesStart + (long)capacity * EntrySize;
            int hashCode = _comparer.GetHashCode(key) & int.MaxValue;
            int bucketIndex = hashCode % bucketCount;
            int prev = -1;
            int steps = 0;
            for (int i = ReadBucket(bucketsStart, bucketIndex); i >= 0; i = BufferNext)
            {
                CheckChainNode(i, ++steps, slotCount);
                LoadEntry(i);
                if (BufferHashCode != hashCode || !_comparer.Equals(BufferKey, key))
                {
                    prev = i;
                    continue;
                }
                int next = BufferNext;
                value = BufferValue;
                if (prev < 0)
                {
                    WriteBucket(bucketsStart, bucketIndex, next);
                }
                else
                {
                    LoadEntry(prev);
                    BufferNext = next;
                    StoreEntry(prev);
                }
                // 释放槽位, 挂到空闲链头
                int freeList = GetHeaderInt(HdrFreeList);   // _headerBuffer 是上面 ReadHeader 读进来的
                BufferHashCode = -1;
                BufferNext = freeList;
                BufferKey = default;
                BufferValue = default;
                StoreEntry(i);
                // freeList / freeCount 在头部是连续的 8 字节, 一次写完
                SetHeaderInt(HdrFreeList, i);
                SetHeaderInt(HdrFreeCount, freeCount + 1);
                WriteAt(HdrFreeList, _headerBuffer, HdrFreeList, 8);
                return true;
            }
            value = default;
            return false;
        }

        public void Clear()
        {
            ThrowIfDisposed();
            ReadHeader(out int bucketCount, out int count, out _, out int capacity, out _);
            if (count == 0)
                return;
            FillBuckets(-1, EntriesStart + (long)capacity * EntrySize, bucketCount);
            // entries 区不用清零: 高水位线归零之后所有槽位都不可见
            SetHeaderInt(HdrCount, 0);
            SetHeaderInt(HdrFreeList, -1);
            SetHeaderInt(HdrFreeCount, 0);
            WriteAt(HdrCount, _headerBuffer, HdrCount, 12);
        }

        //=====================================================================
        // 指针式访问: 拿到 entry 偏移后可以直接读写, 省掉一次哈希查找
        //=====================================================================

        /// <summary>
        /// entry 偏移是否落在已分配的槽位区间内(只查范围, 不查槽位是否还活着;
        /// 想知道能不能读, 直接调 GetValueAt, 它对已删除的槽位会抛异常)
        /// </summary>
        public bool IsValidEntryOffset(int entryOffset)
        {
            return entryOffset >= 0 && entryOffset % EntrySize == 0 && entryOffset < UsedSlotCount * EntrySize;
        }

        /// <summary>按 entry 偏移读键</summary>
        public TKey GetKeyAt(int entryOffset)
        {
            ThrowIfDisposed();
            LoadLiveEntry(entryOffset);
            return BufferKey;
        }

        /// <summary>按 entry 偏移读值</summary>
        public TValue GetValueAt(int entryOffset)
        {
            ThrowIfDisposed();
            LoadLiveEntry(entryOffset);
            return BufferValue;
        }

        /// <summary>按 entry 偏移写入新值(原地覆盖, 不改变哈希表结构)</summary>
        public void SetValueAt(int entryOffset, TValue value)
        {
            ThrowIfDisposed();
            LoadLiveEntry(entryOffset);
            BufferValue = value;
            StoreEntry(entryOffset);
        }

        /// <summary>
        /// 按偏移把一条**存活**的 entry 读进公共缓冲区。偏移越界或者指向已删除的空闲槽位都抛异常,
        /// 不让调用方拿到一条 hashCode=-1 的垃圾记录。
        /// </summary>
        private void LoadLiveEntry(int entryOffset)
        {
            int usedSlots = UsedSlotCount;
            if (entryOffset < 0 || entryOffset % EntrySize != 0 || entryOffset >= usedSlots * EntrySize)
                throw new ArgumentOutOfRangeException(nameof(entryOffset), $"entry 偏移 {entryOffset} 越界, 合法范围是 [0, {usedSlots * EntrySize}) 且必须是 {EntrySize} 的整倍数!");
            LoadEntry(entryOffset);
            if (BufferHashCode < 0)
                throw new ArgumentException($"entry 偏移 {entryOffset} 指向的槽位已经被删除了!", nameof(entryOffset));
        }

        /// <summary>按 entry 偏移取下一个 entry 的偏移, -1 表示链尾</summary>
        public int GetNextEntryOffset(int entryOffset)
        {
            ThrowIfDisposed();
            LoadEntry(entryOffset);
            return BufferNext;
        }

        //=====================================================================
        // IDictionary<TKey, TValue>
        //=====================================================================

        public TValue this[TKey key]
        {
            get
            {
                int entryOffset = FindEntry(key);
                if (entryOffset < 0)
                    throw new KeyNotFoundException($"没有找到键 {key}!");
                // FindEntry 命中时缓冲区里留着的就是这条 entry, 不用再读一次
                return BufferValue;
            }
            set
            {
                Insert(key, value, false, true, out _, out _);
            }
        }

        public void Add(TKey key, TValue value)
        {
            Insert(key, value, true, false, out _, out _);
        }

        public bool TryAdd(TKey key, TValue value)
        {
            return Insert(key, value, false, true, out _, out _);
        }

        public bool TryAdd(TKey key, TValue value, out TValue oldValue)
        {
            return Insert(key, value, false, true, out oldValue, out _);
        }

        public bool TryAdd(TKey key, TValue value, bool replace)
        {
            return Insert(key, value, false, replace, out _, out _);
        }

        public bool TryAdd(TKey key, TValue value, bool replace, out TValue oldValue)
        {
            return Insert(key, value, false, replace, out oldValue, out _);
        }

        public bool ContainsKey(TKey key)
        {
            return FindEntry(key) >= 0;
        }

        public bool ContainsValue(TValue value)
        {
            ThrowIfDisposed();
            var comparer = EqualityComparer<TValue>.Default;
            int usedSlots = UsedSlotCount;
            for (int i = 0; i < usedSlots; i++)
            {
                LoadEntry(i * EntrySize);
                if (BufferHashCode >= 0 && comparer.Equals(BufferValue, value))
                    return true;
            }
            return false;
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            return TryGetValue(key, out value, out _);
        }

        /// <summary>取值的同时把 entry 偏移一起返回, 后续可以用 GetValueAt / SetValueAt 直接访问</summary>
        public bool TryGetValue(TKey key, out TValue value, out int entryOffset)
        {
            entryOffset = FindEntry(key);
            if (entryOffset >= 0)
            {
                // FindEntry 命中时缓冲区里留着的就是这条 entry, 不用再读一次
                value = BufferValue;
                return true;
            }
            value = default;
            return false;
        }

        public TValue GetValueOrDefault(TKey key)
        {
            int entryOffset = FindEntry(key);
            if (entryOffset < 0)
                return default;
            return BufferValue;
        }

        public TKey[] ToKeyArray()
        {
            ThrowIfDisposed();
            var array = new TKey[Count];
            int index = 0;
            int usedSlots = UsedSlotCount;
            for (int i = 0; i < usedSlots; i++)
            {
                LoadEntry(i * EntrySize);
                if (BufferHashCode >= 0)
                    array[index++] = BufferKey;
            }
            return array;
        }

        public TValue[] ToValueArray()
        {
            ThrowIfDisposed();
            var array = new TValue[Count];
            int index = 0;
            int usedSlots = UsedSlotCount;
            for (int i = 0; i < usedSlots; i++)
            {
                LoadEntry(i * EntrySize);
                if (BufferHashCode >= 0)
                    array[index++] = BufferValue;
            }
            return array;
        }

        public KeyValuePair<TKey, TValue>[] ToArray()
        {
            ThrowIfDisposed();
            var array = new KeyValuePair<TKey, TValue>[Count];
            int index = 0;
            int usedSlots = UsedSlotCount;
            for (int i = 0; i < usedSlots; i++)
            {
                LoadEntry(i * EntrySize);
                if (BufferHashCode >= 0)
                    array[index++] = new KeyValuePair<TKey, TValue>(BufferKey, BufferValue);
            }
            return array;
        }

        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int index)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));
            if (index < 0 || index > array.Length)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (array.Length - index < Count)
                throw new ArgumentException("目标数组空间不足!");
            ThrowIfDisposed();
            int usedSlots = UsedSlotCount;
            for (int i = 0; i < usedSlots; i++)
            {
                LoadEntry(i * EntrySize);
                if (BufferHashCode >= 0)
                    array[index++] = new KeyValuePair<TKey, TValue>(BufferKey, BufferValue);
            }
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item)
        {
            Add(item.Key, item.Value);
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item)
        {
            if (FindEntry(item.Key) < 0)
                return false;
            return EqualityComparer<TValue>.Default.Equals(BufferValue, item.Value);
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
        {
            if (FindEntry(item.Key) < 0)
                return false;
            if (!EqualityComparer<TValue>.Default.Equals(BufferValue, item.Value))
                return false;
            return Remove(item.Key);
        }

        ICollection<TKey> IDictionary<TKey, TValue>.Keys => ToKeyArray();

        ICollection<TValue> IDictionary<TKey, TValue>.Values => ToValueArray();

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => ToKeyArray();

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => ToValueArray();

        public Enumerator GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return new Enumerator(this);
        }

        //=====================================================================
        // 收尾
        //=====================================================================

        /// <summary>把流缓冲区里的数据刷到磁盘。只影响别的进程能不能读到最新数据, 不刷也不影响本对象继续读写。</summary>
        public void Flush()
        {
            ThrowIfDisposed();
            _stream.Flush();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(GetType().Name);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            try
            {
                _stream.Flush();
            }
            finally
            {
                // 流是调用方传进来的就别关, 免得把人家的流关掉了
                if (_ownsStream)
                    _stream.Dispose();
            }
        }

        /// <summary>
        /// 顺序遍历 entries 区。因为 buckets 不在内存里, 这里做不到像 FastDictionary 那样按桶遍历,
        /// 只能按 entry 槽位顺序扫, 跳过已删除的槽位。遍历范围在构造枚举器时从文件头取一次快照。
        /// </summary>
        public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>, IDisposable
        {
            private readonly FileDictionary<TKey, TValue> _dictionary;
            private readonly int _endOffset;
            private int _offset;
            private KeyValuePair<TKey, TValue> _current;

            internal Enumerator(FileDictionary<TKey, TValue> dictionary)
            {
                _dictionary = dictionary;
                _offset = 0;
                _endOffset = dictionary.UsedSlotCount * EntrySize;
                _current = default;
            }

            public bool MoveNext()
            {
                while (_offset < _endOffset)
                {
                    _dictionary.LoadEntry(_offset);
                    _offset += EntrySize;
                    if (_dictionary.BufferHashCode >= 0)
                    {
                        _current = new KeyValuePair<TKey, TValue>(_dictionary.BufferKey, _dictionary.BufferValue);
                        return true;
                    }
                }
                _offset = _endOffset + EntrySize;
                _current = default;
                return false;
            }

            public KeyValuePair<TKey, TValue> Current => _current;

            object IEnumerator.Current => _current;

            public void Reset()
            {
                _offset = 0;
                _current = default;
            }

            public void Dispose()
            {
            }
        }
    }
}
