using System;
using System.Threading;

namespace Net.System
{
    /// <summary>
    /// 多线程安全固定长度无锁队列
    /// </summary>
    /// <typeparam name="T">指定队列中元素的类型。</typeparam>
    /// <remarks>
    /// 这是一个固定长度的环形缓冲区队列，使用无锁算法实现线程安全。
    /// 初始化时分配所有内存，当队列满时Enqueue返回false。
    /// </remarks>
    public class FixedQueueSafe<T>
    {
        private readonly T[] _buffer;           // 固定大小的缓冲区
        private readonly bool[] _hasValue;      // 对应位置是否有有效数据
        private readonly int _capacity;         // 队列容量

        private int _head;                      // 队头索引
        private int _tail;                      // 队尾索引
        private int _count;                     // 当前元素数量

        /// <summary>
        /// 获取队列的容量
        /// </summary>
        public int Capacity => _capacity;

        /// <summary>
        /// 获取队列中的元素数量
        /// </summary>
        public int Count => _count;

        /// <summary>
        /// 获取队列是否为空
        /// </summary>
        public bool IsEmpty => Count == 0;

        /// <summary>
        /// 获取队列是否已满
        /// </summary>
        public bool IsFull => Count >= _capacity;

        /// <summary>
        /// 使用默认容量（1024）初始化 <see cref="QueueSafe{T}"/> 类的新实例
        /// </summary>
        public FixedQueueSafe() : this(1024)
        {
        }

        /// <summary>
        /// 使用指定容量初始化 <see cref="QueueSafe{T}"/> 类的新实例
        /// </summary>
        /// <param name="capacity">队列容量</param>
        /// <exception cref="ArgumentOutOfRangeException">capacity 小于或等于 0</exception>
        public FixedQueueSafe(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量必须大于0");

            _capacity = capacity;
            _buffer = new T[capacity];
            _hasValue = new bool[capacity];
            _head = 0;
            _tail = -1;
            _count = 0;
        }

        /// <summary>
        /// 尝试将对象添加到队列的末尾
        /// </summary>
        /// <param name="item">要添加到队列的对象</param>
        /// <returns>如果成功添加则返回 true，如果队列已满则返回 false</returns>
        public bool Enqueue(T item)
        {
            var spin = new SpinWait();

            while (true)
            {
                int currentCount = _count;

                // 检查队列是否已满
                if (currentCount >= _capacity)
                    return false;

                // 尝试增加计数
                if (Interlocked.CompareExchange(ref _count, currentCount + 1, currentCount) != currentCount)
                {
                    spin.SpinOnce();
                    continue;
                }

                // 成功获得位置，计算尾索引
                int originalTail, newTail;

                do
                {
                    originalTail = _tail;
                    newTail = (originalTail + 1) % _capacity;

                    // 检查目标位置是否可用
                    int head = _head;
                    int usedCount = (newTail >= head) ? (newTail - head) : (_capacity - head + newTail);
                    if (usedCount >= _capacity) // 不应该发生，但安全检查
                    {
                        // 回滚计数
                        Interlocked.Decrement(ref _count);
                        return false;
                    }
                }
                while (Interlocked.CompareExchange(ref _tail, newTail, originalTail) != originalTail);

                // 计算实际的写入位置
                int writePos = newTail;

                // 写入数据
                _buffer[writePos] = item;
                _hasValue[writePos] = true;

                return true;
            }
        }

        /// <summary>
        /// 尝试移除并返回队列开头的对象
        /// </summary>
        /// <param name="result">
        /// 当此方法返回时，如果操作成功，<paramref name="result"/> 包含
        /// 从队列开头移除的对象。如果没有可用的对象可供移除，则为 default(T)。
        /// </param>
        /// <returns>如果成功从队列开头移除并返回了一个元素，则为 true；否则为 false。</returns>
        public bool TryDequeue(out T result)
        {
            var spin = new SpinWait();

            while (true)
            {
                int currentCount = _count;

                if (currentCount <= 0)
                {
                    result = default;
                    return false;
                }

                // 尝试减少计数
                if (Interlocked.CompareExchange(ref _count, currentCount - 1, currentCount) != currentCount)
                {
                    spin.SpinOnce();
                    continue;
                }

                // 读取队头位置
                int originalHead, newHead;

                do
                {
                    originalHead = _head;
                    newHead = (originalHead + 1) % _capacity;

                }
                while (Interlocked.CompareExchange(ref _head, newHead, originalHead) != originalHead);

                // 计算实际的读取位置
                int readPos = originalHead;

                // 等待数据可见
                SpinWait readSpin = new SpinWait();
                while (!_hasValue[readPos])
                {
                    readSpin.SpinOnce();
                }

                // 读取数据
                result = _buffer[readPos];

                // 清理数据
                _buffer[readPos] = default;
                _hasValue[readPos] = false;

                return true;
            }
        }

        /// <summary>
        /// 尝试从队列的开头返回一个对象而不移除它
        /// </summary>
        /// <param name="result">当此方法返回时，<paramref name="result"/> 包含一个来自
        /// 队列开头的对象，或者 default(T)（如果操作失败）。</param>
        /// <returns>如果成功返回一个对象，则为 true；否则为 false。</returns>
        public bool TryPeek(out T result)
        {
            int currentCount = _count;
            if (currentCount == 0)
            {
                result = default;
                return false;
            }

            int headPos = _head;

            // 等待数据可见
            var spin = new SpinWait();
            int retryCount = 0;
            const int maxRetry = 100; // 最大重试次数

            while (!_hasValue[headPos])
            {
                spin.SpinOnce();
                retryCount++;

                // 如果重试次数过多，检查队列是否为空
                if (retryCount > maxRetry || _count == 0)
                {
                    result = default;
                    return false;
                }
            }

            result = _buffer[headPos];
            return true;
        }

        /// <summary>
        /// 清空队列
        /// </summary>
        public void Clear()
        {
            var spin = new SpinWait();

            while (true)
            {
                int currentCount = _count;
                if (currentCount == 0)
                {
                    // 重置头尾指针
                    Interlocked.Exchange(ref _head, 0);
                    Interlocked.Exchange(ref _tail, -1);
                    return;
                }

                // 尝试一次性清空
                if (Interlocked.CompareExchange(ref _count, 0, currentCount) == currentCount)
                {
                    // 清理所有有值的位置
                    int head = _head;
                    for (int i = 0; i < currentCount; i++)
                    {
                        int pos = (head + i) % _capacity;
                        if (_hasValue[pos])
                        {
                            _buffer[pos] = default;
                            _hasValue[pos] = false;
                        }
                    }

                    // 重置头尾指针
                    Interlocked.Exchange(ref _head, 0);
                    Interlocked.Exchange(ref _tail, -1);
                    return;
                }

                spin.SpinOnce();
            }
        }
    }
}