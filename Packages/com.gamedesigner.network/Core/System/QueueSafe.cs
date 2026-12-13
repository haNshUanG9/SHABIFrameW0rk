using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Threading;

namespace Net.System
{
    /// <summary>
    /// IProducerConsumerCollection 的调试器视图，使其在特定时间点浏览集合内容变得简单。
    /// </summary>
    /// <typeparam name="T">存储元素的类型。</typeparam>
    internal sealed class QueueSafeDebugView<T>
    {
        private readonly IProducerConsumerCollection<T> m_collection; // 被查看的集合。

        /// <summary>
        /// 为提供的集合对象构造一个新的调试器视图对象。
        /// </summary>
        /// <param name="collection">要在调试器中浏览的集合。</param>
        public QueueSafeDebugView(IProducerConsumerCollection<T> collection)
        {
            m_collection = collection ?? throw new ArgumentNullException("collection");
        }

        /// <summary>
        /// 返回底层集合元素的快照。
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
        public T[] Items
        {
            get { return m_collection.ToArray(); }
        }

    }

    /// <summary>
    /// 多线程安全队列
    /// </summary>
    /// <typeparam name="T">指定队列中元素的类型。</typeparam>
    /// <remarks>
    /// <see cref="QueueSafe{T}"/> 的所有公共和受保护成员都是线程安全的，可以
    /// 从多个线程同时使用。
    /// </remarks>
    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(typeof(QueueSafeDebugView<>))]
    public class QueueSafe<T> : IProducerConsumerCollection<T>, IReadOnlyCollection<T>
    {
        private volatile Segment m_head; // 队列头节点
        private volatile Segment m_tail; // 队列尾节点
        private const int SEGMENT_SIZE = 32; // 每个段的大小

        // 快照计数，GetEnumerator()、ToList() 和 ToArray() 操作会生成快照。
        internal volatile int m_numSnapshotTakers = 0;

        /// <summary>
        /// 初始化 <see cref="QueueSafe{T}"/> 类的新实例。
        /// </summary>
        public QueueSafe()
        {
            m_head = m_tail = new Segment(0, this);
        }

        /// <summary>
        /// 从现有集合初始化队列内容。
        /// </summary>
        /// <param name="collection">用于复制元素的集合。</param>
        private void InitializeFromCollection(IEnumerable<T> collection)
        {
            Segment localTail = new Segment(0, this);//使用此局部变量以避免额外的易失性读写。这是安全的，因为它只在构造函数中被调用。
            m_head = localTail;

            int index = 0;
            foreach (T element in collection)
            {
                Contract.Assert(index >= 0 && index < SEGMENT_SIZE);
                localTail.UnsafeAdd(element);
                index++;

                if (index >= SEGMENT_SIZE)
                {
                    localTail = localTail.UnsafeGrow();
                    index = 0;
                }
            }

            m_tail = localTail;
        }

        /// <summary>
        /// 初始化 <see cref="QueueSafe{T}"/> 类的新实例，该实例包含从指定集合
        /// 复制的元素。
        /// </summary>
        /// <param name="collection">其元素被复制到新的 <see
        /// cref="QueueSafe{T}"/> 的集合。</param>
        /// <exception cref="T:System.ArgumentNullException">参数 <paramref name="collection"/> 为
        /// null。</exception>
        public QueueSafe(IEnumerable<T> collection)
        {
            if (collection == null)
            {
                throw new ArgumentNullException("collection");
            }

            InitializeFromCollection(collection);
        }

        /// <summary>
        /// 从 <see cref="T:System.Collections.ICollection"/> 复制元素到 <see
        /// cref="T:System.Array"/>，从特定的
        /// <see cref="T:System.Array"/> 索引开始。
        /// </summary>
        /// <param name="array">一维 <see cref="T:System.Array">Array</see>，它是从
        /// <see cref="T:System.Collections.Concurrent.ConcurrentBag"/> 复制的元素的
        /// 目标。 <see cref="T:System.Array">Array</see> 必须具有从零开始的索引。</param>
        /// <param name="index">复制在 <paramref name="array"/> 中从零开始的索引。</param>
        /// <exception cref="ArgumentNullException"><paramref name="array"/> 是空引用（Visual Basic 中为 Nothing）。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> 小于
        /// 零。</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="array"/> 是多维的。 -或-
        /// <paramref name="array"/> 没有基于零的索引。 -或-
        /// <paramref name="index"/> 等于或大于 <paramref name="array"/> 的长度
        /// -或- 源 <see cref="T:System.Collections.ICollection"/> 中的元素数
        /// 大于从 <paramref name="index"/> 到目标
        /// <paramref name="array"/> 末尾的可用空间。 -或- 源 <see
        /// cref="T:System.Collections.ICollection"/> 的类型无法自动转换为
        /// 目标 <paramref name="array"/> 的类型。
        /// </exception>
        void ICollection.CopyTo(Array array, int index)
        {
            // 验证参数。
            if (array == null)
            {
                throw new ArgumentNullException("array");
            }

            // 我们必须小心避免损坏数组，因此我们将首先累积一个
            // 内部元素列表，然后将其复制到数组。这需要
            // 一些额外的分配，但这是必要的，因为我们事先不知道
            // 数组是否足够大以容纳堆栈的内容。
            ((ICollection)ToList()).CopyTo(array, index);
        }

        /// <summary>
        /// 获取一个值，该值指示对 <see cref="T:System.Collections.ICollection"/> 的访问
        /// 是否与 SyncRoot 同步。
        /// </summary>
        /// <value>如果对 <see cref="T:System.Collections.ICollection"/> 的访问是同步的
        /// 与 SyncRoot 同步，则为 true；否则为 false。对于 <see cref="QueueSafe{T}"/>，此属性始终
        /// 返回 false。</value>
        bool ICollection.IsSynchronized
        {
            // 获取一个值，该值指示对此集合的访问是否同步。始终返回 false。
            // 原因很微妙。虽然访问确实是线程安全的，但锁定 SyncRoot 并不能
            // 防止并发推送和弹出操作，而此属性
            // 通常会指示这一点；这是因为我们在内部使用 CAS 操作而不是真正的锁。
            get { return false; }
        }


        /// <summary>
        /// 获取可用于同步对 <see cref="T:System.Collections.ICollection"/> 访问的对象。此属性不受支持。
        /// </summary>
        /// <exception cref="T:System.NotSupportedException">不支持 SyncRoot 属性。</exception>
        object ICollection.SyncRoot
        {
            get
            {
                throw new NotSupportedException("ConcurrentCollection_SyncRoot_NotSupported");
            }
        }

        /// <summary>
        /// 返回一个遍历集合的枚举器。
        /// </summary>
        /// <returns>可用于循环访问集合的 <see cref="T:System.Collections.IEnumerator"/>。</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable<T>)this).GetEnumerator();
        }

        /// <summary>
        /// 尝试将对象添加到 <see cref="T:System.Collections.Concurrent.IProducerConsumerCollection{T}"/>。
        /// </summary>
        /// <param name="item">要添加到 <see cref="T:System.Collections.Concurrent.IProducerConsumerCollection{T}"/> 的对象。该值对于引用类型可以是空引用
        /// (Visual Basic 中为 Nothing)。
        /// </param>
        /// <returns>如果对象添加成功，则为 true；否则为 false。</returns>
        /// <remarks>对于 <see cref="QueueSafe{T}"/>，此操作始终将对象添加到
        /// <see cref="QueueSafe{T}"/> 的末尾
        /// 并返回 true。</remarks>
        bool IProducerConsumerCollection<T>.TryAdd(T item)
        {
            Enqueue(item);
            return true;
        }

        /// <summary>
        /// 尝试从 <see cref="T:System.Collections.Concurrent.IProducerConsumerCollection{T}"/>
        /// 移除并返回一个对象。
        /// </summary>
        /// <param name="item">
        /// 当此方法返回时，如果操作成功，<paramref name="item"/> 包含
        /// 被移除的对象。如果没有可用的对象可供移除，则该值未指定。
        /// </param>
        /// <returns>如果成功移除并返回了一个元素，则为 true；否则为 false。</returns>
        /// <remarks>对于 <see cref="QueueSafe{T}"/>，此操作将尝试从
        /// <see cref="QueueSafe{T}"/> 的开头移除对象。
        /// </remarks>
        bool IProducerConsumerCollection<T>.TryTake(out T item)
        {
            return TryDequeue(out item);
        }

        /// <summary>
        /// 获取一个指示 <see cref="QueueSafe{T}"/> 是否为空的值。
        /// </summary>
        /// <value>如果 <see cref="QueueSafe{T}"/> 为空，则为 true；否则为 false。</value>
        /// <remarks>
        /// 用于确定集合是否包含任何项，建议使用此属性
        /// 而不是从 <see cref="Count"/> 属性中获取项数并将其与
        /// 0 进行比较。 但是，由于此集合旨在并发访问，因此
        /// 可能在 <see cref="IsEmpty"/> 返回后，另一个线程将修改集合，从而使其结果
        /// 失效。
        /// </remarks>
        public bool IsEmpty
        {
            get
            {
                Segment head = m_head;
                if (!head.IsEmpty)
                    //快速路径1：
                    //如果当前头部不为空，则队列不为空
                    return false;
                else if (head.Next == null)
                    //快速路径2：
                    //如果当前头部为空且它是最后一个段
                    //则队列为空
                    return true;
                else
                //慢速路径：
                //当前头部为空且它不是最后一个段，
                //这意味着另一个线程正在增长新段
                {
                    SpinWait spin = new SpinWait();
                    while (head.IsEmpty)
                    {
                        if (head.Next == null)
                            return true;

                        spin.SpinOnce();
                        head = m_head;
                    }
                    return false;
                }
            }
        }

        /// <summary>
        /// 将 <see cref="QueueSafe{T}"/> 中存储的元素复制到新数组。
        /// </summary>
        /// <returns>一个新数组，包含从 <see cref="QueueSafe{T}"/> 复制的元素的快照。</returns>
        public T[] ToArray()
        {
            return ToList().ToArray();
        }

        /// <summary>
        /// 将 <see cref="QueueSafe{T}"/> 的元素复制到新的 <see cref="T:System.Collections.Generic.List{T}"/>。
        /// </summary>
        /// <returns>一个新的 <see cref="T:System.Collections.Generic.List{T}"/>，包含从
        /// <see cref="QueueSafe{T}"/> 复制的元素的快照。</returns>
        private List<T> ToList()
        {
            // 增加活动快照计数器的数量。此增加必须在快照被
            // 获取之前发生。同时，减少必须在列表复制结束后发生。只有这样，才能
            // 在 Segment.TryRemove() 检查 m_numSnapshotTakers == 0 时消除竞争条件。
            Interlocked.Increment(ref m_numSnapshotTakers);

            List<T> list = new List<T>();
            try
            {
                // 在缓冲区中存储头和尾的位置，
                GetHeadTailPositions(out Segment head, out Segment tail, out int headLow, out int tailHigh);

                if (head == tail)
                {
                    head.AddToList(list, headLow, tailHigh);
                }
                else
                {
                    head.AddToList(list, headLow, SEGMENT_SIZE - 1);
                    Segment curr = head.Next;
                    while (curr != tail)
                    {
                        curr.AddToList(list, 0, SEGMENT_SIZE - 1);
                        curr = curr.Next;
                    }
                    // 添加尾段
                    tail.AddToList(list, 0, tailHigh);
                }
            }
            finally
            {
                // 此减少必须在复制结束后发生。
                Interlocked.Decrement(ref m_numSnapshotTakers);
            }
            return list;
        }

        /// <summary>
        /// 存储当前头部和尾部的位置。
        /// </summary>
        /// <param name="head">返回头部段</param>
        /// <param name="tail">返回尾部段</param>
        /// <param name="headLow">返回头部偏移，值范围 [0, SEGMENT_SIZE]</param>
        /// <param name="tailHigh">返回尾部偏移，值范围 [-1, SEGMENT_SIZE-1]</param>
        private void GetHeadTailPositions(out Segment head, out Segment tail, out int headLow, out int tailHigh)
        {
            head = m_head;
            tail = m_tail;
            headLow = head.Low;
            tailHigh = tail.High;
            SpinWait spin = new SpinWait();

            // 我们循环直到观察到的值稳定且合理。
            // 这确保我们可以容忍其他方法引起的任何更新顺序。
            while (
                // 如果头部和尾部发生变化，重试
                head != m_head || tail != m_tail
                // 如果低位和高位指针，重试
                || headLow != head.Low || tailHigh != tail.High
                // 如果由于并发增长和出队导致头部跳到尾部前面，重试
                || head.m_index > tail.m_index)
            {
                spin.SpinOnce();
                head = m_head;
                tail = m_tail;
                headLow = head.Low;
                tailHigh = tail.High;
            }
        }


        /// <summary>
        /// 获取包含在 <see cref="QueueSafe{T}"/> 中的元素数。
        /// </summary>
        /// <value>包含在 <see cref="QueueSafe{T}"/> 中的元素数。</value>
        /// <remarks>
        /// 用于确定集合是否包含任何项，建议使用 <see cref="IsEmpty"/>
        /// 属性而不是从 <see cref="Count"/> 属性获取项数并将其与
        /// 0 进行比较。
        /// </remarks>
        public int Count
        {
            get
            {
                // 在缓冲区中存储头部和尾部的位置，
                GetHeadTailPositions(out Segment head, out Segment tail, out int headLow, out int tailHigh);

                if (head == tail)
                {
                    return tailHigh - headLow + 1;
                }

                // 头部段
                int count = SEGMENT_SIZE - headLow;

                // 中间段（如果有）是满的。
                // 我们不处理溢出，以与 CLR 中泛型类型的行为保持一致。
                count += SEGMENT_SIZE * ((int)(tail.m_index - head.m_index - 1));

                // 尾部段
                count += tailHigh + 1;

                return count;
            }
        }


        /// <summary>
        /// 从指定的数组索引开始，将 <see cref="QueueSafe{T}"/> 的元素复制到现有的一维 <see cref="T:System.Array">Array</see>。
        /// </summary>
        /// <param name="array">一维 <see cref="T:System.Array">Array</see>，它是从
        /// <see cref="QueueSafe{T}"/> 复制的元素的目标。<see cref="T:System.Array">Array</see> 必须具有从零开始的
        /// 索引。</param>
        /// <param name="index">在 <paramref name="array"/> 中从零开始复制的索引。</param>
        /// <exception cref="ArgumentNullException"><paramref name="array"/> 是空引用（Visual Basic 中为 Nothing）。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> 小于
        /// 零。</exception>
        /// <exception cref="ArgumentException"><paramref name="index"/> 等于或大于
        /// <paramref name="array"/> 的长度
        /// -或- 源 <see cref="QueueSafe{T}"/> 中的元素数大于
        /// 从 <paramref name="index"/> 到目标 <paramref name="array"/> 末尾的可用空间。
        /// </exception>
        public void CopyTo(T[] array, int index)
        {
            if (array == null)
            {
                throw new ArgumentNullException("array");
            }

            // 我们必须小心避免损坏数组，因此我们将首先累积一个
            // 内部元素列表，然后将其复制到数组。这需要
            // 一些额外的分配，但这是必要的，因为我们事先不知道
            // 数组是否足够大以容纳堆栈的内容。
            ToList().CopyTo(array, index);
        }


        /// <summary>
        /// 返回一个循环访问 <see cref="QueueSafe{T}"/> 的枚举器。
        /// </summary>
        /// <returns><see cref="QueueSafe{T}"/> 内容的枚举器。</returns>
        /// <remarks>
        /// 枚举表示队列内容的即时快照。
        /// 它不反映调用 <see cref="GetEnumerator"/> 之后对集合的任何更新。
        /// 枚举器可以安全地同时用于对队列的读取和写入。
        /// </remarks>
        public IEnumerator<T> GetEnumerator()
        {
            // 增加活动快照计数器的数量。此增加必须在快照被
            // 获取之前发生。同时，减少必须在枚举结束后发生。只有这样，才能
            // 在 Segment.TryRemove() 检查 m_numSnapshotTakers == 0 时消除竞争条件。
            Interlocked.Increment(ref m_numSnapshotTakers);

            // 获取队列的快照。
            // 此处有一个设计缺陷：如果发生 Thread.Abort()，我们无法减少 m_numSnapshotTakers。但我们不能
            // 用 try/finally 块包装下面的代码，否则减少将在 GetEnumerator (head, tail, headLow, tailHigh) 方法中的
            // yield return 语句之前发生。
            GetHeadTailPositions(out Segment head, out Segment tail, out int headLow, out int tailHigh);

            // 如果我们将 yield-return 放在这里，迭代器将被延迟求值。结果导致
            // 队列的快照不是在 GetEnumerator 初始化时获取，而是在首次调用 MoveNext() 时
            // 才获取。这与现有的泛型集合不一致。为了防止这种情况，我们将
            // m_head 的值捕获到缓冲区中，并调用辅助方法。
            // 过去的做法是返回 ToList().GetEnumerator()，但 ToList() 会造成
            // 不必要的性能损失。
            return GetEnumerator(head, tail, headLow, tailHigh);
        }

        /// <summary>
        /// GetEnumerator 的辅助方法，用于分离 yield return 语句，并防止延迟求值。
        /// </summary>
        private IEnumerator<T> GetEnumerator(Segment head, Segment tail, int headLow, int tailHigh)
        {
            try
            {
                SpinWait spin = new SpinWait();

                if (head == tail)
                {
                    for (int i = headLow; i <= tailHigh; i++)
                    {
                        // 如果该位置被入队操作保留，但值尚未写入，
                        // 则自旋直到该值可用。
                        spin.Reset();
                        while (!head.m_state[i].m_value)
                        {
                            spin.SpinOnce();
                        }
                        yield return head.m_array[i];
                    }
                }
                else
                {
                    // 在头部段上迭代
                    for (int i = headLow; i < SEGMENT_SIZE; i++)
                    {
                        // 如果该位置被入队操作保留，但值尚未写入，
                        // 则自旋直到该值可用。
                        spin.Reset();
                        while (!head.m_state[i].m_value)
                        {
                            spin.SpinOnce();
                        }
                        yield return head.m_array[i];
                    }
                    // 在中间段上迭代
                    Segment curr = head.Next;
                    while (curr != tail)
                    {
                        for (int i = 0; i < SEGMENT_SIZE; i++)
                        {
                            // 如果该位置被入队操作保留，但值尚未写入，
                            // 则自旋直到该值可用。
                            spin.Reset();
                            while (!curr.m_state[i].m_value)
                            {
                                spin.SpinOnce();
                            }
                            yield return curr.m_array[i];
                        }
                        curr = curr.Next;
                    }

                    // 在尾部段上迭代
                    for (int i = 0; i <= tailHigh; i++)
                    {
                        // 如果该位置被入队操作保留，但值尚未写入，
                        // 则自旋直到该值可用。
                        spin.Reset();
                        while (!tail.m_state[i].m_value)
                        {
                            spin.SpinOnce();
                        }
                        yield return tail.m_array[i];
                    }
                }
            }
            finally
            {
                // 此减少必须在枚举结束后发生。
                Interlocked.Decrement(ref m_numSnapshotTakers);
            }
        }

        /// <summary>
        /// 将对象添加到 <see cref="QueueSafe{T}"/> 的末尾。
        /// </summary>
        /// <param name="item">要添加到 <see cref="QueueSafe{T}"/> 末尾的对象。该值对于引用类型可以是空引用
        /// （Visual Basic 中为 Nothing）。
        /// </param>
        public void Enqueue(T item)
        {
            SpinWait spin = new SpinWait();
            while (true)
            {
                Segment tail = m_tail;
                if (tail.TryAppend(item))
                    return;
                spin.SpinOnce();
            }
        }


        /// <summary>
        /// 尝试移除并返回 <see cref="QueueSafe{T}"/> 开头的对象。
        /// </summary>
        /// <param name="result">
        /// 当此方法返回时，如果操作成功，<paramref name="result"/> 包含
        /// 从 <see cref="QueueSafe{T}"/> 开头移除的对象。如果没有可用的对象可供移除，则该值未指定。
        /// </param>
        /// <returns>如果成功从 <see cref="QueueSafe{T}"/> 开头移除并返回了一个元素
        /// ，则为 true；否则为 false。</returns>
        public bool TryDequeue(out T result)
        {
            while (!IsEmpty)
            {
                Segment head = m_head;
                if (head.TryRemove(out result))
                    return true;
                // 由于 IsEmpty 方法会自旋，我们不需要在 while 循环中自旋
            }
            result = default;
            return false;
        }

        /// <summary>
        /// 尝试从 <see cref="QueueSafe{T}"/> 的开头返回一个对象
        /// 而不移除它。
        /// </summary>
        /// <param name="result">当此方法返回时，<paramref name="result"/> 包含一个来自
        /// <see cref="T:System.Collections.Concurrent.ConccurrentQueue{T}"/> 开头的对象，或者一个
        /// 未指定的值（如果操作失败）。</param>
        /// <returns>如果成功返回一个对象，则为 true；否则为 false。</returns>
        public bool TryPeek(out T result)
        {
            Interlocked.Increment(ref m_numSnapshotTakers);

            while (!IsEmpty)
            {
                Segment head = m_head;
                if (head.TryPeek(out result))
                {
                    Interlocked.Decrement(ref m_numSnapshotTakers);
                    return true;
                }
                // 由于 IsEmpty 方法会自旋，我们不需要在 while 循环中自旋
            }
            result = default;
            Interlocked.Decrement(ref m_numSnapshotTakers);
            return false;
        }


        /// <summary>
        /// 用于 ConcurrentQueue 的私有类。
        /// 队列是多个小数组组成的链表，每个节点称为一个段。
        /// 一个段包含一个数组、指向下一个段的指针，以及 m_low 和 m_high 索引，
        /// 记录数组的第一个和最后一个有效元素。
        /// </summary>
        private class Segment
        {
            // 我们定义两个 volatile 数组：m_array 和 m_state。注意，对数组项的访问
            // 没有 volatile 语义。但我们不需要担心加载相邻元素或
            // 对相邻元素进行存储/加载会导致重排序。
            // - 两个存储： 这些有风险，但 CLRv2 内存模型保证了 store-release，因此我们是安全的。
            // - 两个加载： 因为访问了两个 volatile 数组中的各一个项，对数组引用的加载
            //          足以防止对元素的加载进行重排序。
            internal volatile T[] m_array;

            // 对于 m_array 中的每个条目，m_state 中的相应条目指示此位置是否包含
            // 一个有效的值。m_state 初始全部为 false。
            internal volatile VolatileBool[] m_state;

            // 指向下一个段的指针。如果当前段是最后一段，则为 null
            private volatile Segment m_next;

            // 我们使用这个从零开始的索引来跟踪队列已创建的段数，
            // 并计算当前有多少个活动段。
            // * 当前活动段的数量是：m_tail.m_index - m_head.m_index + 1；
            // * 每次 Segment.Grow 操作时，m_index 会增加。我们使用 Int64 类型，并且我们可以安全地
            //   假定它永远不会溢出。要溢出，我们需要进行 2^63 次递增，即使每秒
            //   进行 40 亿 (2^32) 次递增，也需要 2^31 秒，大约 64 年。
            internal readonly long m_index;

            // 第一个和最后一个有效值的索引
            // - m_low 指向此段中下一个要弹出的元素的位置，范围 [0, 无穷大）
            //      m_low >= SEGMENT_SIZE 意味着此段可丢弃
            // - m_high 指向最新推送元素的位置，范围 [-1, 无穷大）
            //      m_high == -1 意味着此段是新段且为空
            //      m_high >= SEGMENT_SIZE-1 意味着此段已准备好增长。
            //        将 m_high 设置为 SEGMENT_SIZE-1 的线程负责增长此段
            // - Math.Min(m_low, SEGMENT_SIZE) > Math.Min(m_high, SEGMENT_SIZE-1) 意味着此段为空
            // - 初始时 m_low =0 且 m_high=-1；
            private volatile int m_low;
            private volatile int m_high;

            private volatile QueueSafe<T> m_source; // 指向父队列的引用

            /// <summary>
            /// 使用指定索引创建并初始化一个段。
            /// </summary>
            internal Segment(long index, QueueSafe<T> source)
            {
                m_array = new T[SEGMENT_SIZE];
                m_state = new VolatileBool[SEGMENT_SIZE]; // 全部初始化为 false
                m_high = -1;
                Contract.Assert(index >= 0);
                m_index = index;
                m_source = source;
            }

            /// <summary>
            /// 返回下一个段
            /// </summary>
            internal Segment Next
            {
                get { return m_next; }
            }


            /// <summary>
            /// 如果当前段为空（没有任何元素可供出队）返回 true，
            /// 否则返回 false
            /// </summary>
            internal bool IsEmpty
            {
                get { return Low > High; }
            }

            /// <summary>
            /// 向当前段的末尾添加一个元素
            /// 专由 ConcurrentQueue.InitializedFromCollection 调用
            /// InitializeFromCollection 负责保证不会发生索引溢出，
            /// 并且没有争用
            /// </summary>
            /// <param name="value"></param>
            internal void UnsafeAdd(T value)
            {
                Contract.Assert(m_high < SEGMENT_SIZE - 1);
                m_high++;
                m_array[m_high] = value;
                m_state[m_high].m_value = true;
            }

            /// <summary>
            /// 创建一个新段并附加到当前段
            /// 不更新 m_tail 指针
            /// 专由 ConcurrentQueue.InitializedFromCollection 调用
            /// InitializeFromCollection 负责保证不会发生索引溢出，
            /// 并且没有争用
            /// </summary>
            /// <returns>对新段的引用</returns>
            internal Segment UnsafeGrow()
            {
                Contract.Assert(m_high >= SEGMENT_SIZE - 1);
                Segment newSegment = new Segment(m_index + 1, m_source); // m_index 是 Int64，我们不需要担心溢出
                m_next = newSegment;
                return newSegment;
            }

            /// <summary>
            /// 创建一个新段并附加到当前段
            /// 更新 m_tail 指针
            /// 在没有争用时调用此方法
            /// </summary>
            internal void Grow()
            {
                // 由于没有争用（其他线程被阻塞，在忙等），所以不需要 CAS
                Segment newSegment = new Segment(m_index + 1, m_source);  // m_index 是 Int64，我们不需要担心溢出
                m_next = newSegment;
                //Contract.Assert(m_source.m_tail == this);
                m_source.m_tail = m_next;
            }


            /// <summary>
            /// 尝试在此段的末尾追加一个元素。
            /// </summary>
            /// <param name="value">要追加的元素</param>
            /// <returns>如果元素被追加，返回 true；如果当前段已满，返回 false</returns>
            /// <remarks>如果追加指定元素成功，并且之后该段已满，
            /// 则增长此段</remarks>
            internal bool TryAppend(T value)
            {
                // 快速检查 m_high 是否已超过边界，如果是，则立即返回
                if (m_high >= SEGMENT_SIZE - 1)
                {
                    return false;
                }

                int newhigh = Interlocked.Increment(ref m_high);
                if (newhigh <= SEGMENT_SIZE - 1)
                {
                    m_array[newhigh] = value;
                    m_state[newhigh].m_value = true;
                }

                // 如果此线程占据了该段的最后一个槽位，则此线程负责
                // 增长一个新段。Grow 调用也必须在 finally 块中以确保可靠性：
                // 如果在 Grow 期间线程中止，其他线程将永远处于忙等状态。
                if (newhigh == SEGMENT_SIZE - 1)
                {
                    Grow();
                }

                // 如果 newhigh <= SEGMENT_SIZE-1，意味着当前线程成功占据了一个位置
                return newhigh <= SEGMENT_SIZE - 1;
            }


            /// <summary>
            /// 尝试从当前段的头部移除一个元素
            /// </summary>
            /// <param name="result">结果。</param>
            /// <returns>仅当当前段为空时返回 false</returns>
            internal bool TryRemove(out T result)
            {
                SpinWait spin = new SpinWait();
                int lowLocal = Low, highLocal = High;
                while (lowLocal <= highLocal)
                {
                    // 尝试更新 m_low
                    if (Interlocked.CompareExchange(ref m_low, lowLocal + 1, lowLocal) == lowLocal)
                    {
                        // 如果指定的值不可用（此位置被一个 push 操作占用，
                        // 但值尚未写入），则自旋
                        SpinWait spinLocal = new SpinWait();
                        while (!m_state[lowLocal].m_value)
                        {
                            spinLocal.SpinOnce();
                        }
                        result = m_array[lowLocal];

                        // 如果没有其他线程在获取快照（GetEnumerator()、ToList() 等），则将已删除的条目重置为 null。
                        // 如果在此条件检查之后 m_numSnapshotTakers 变为 > 0 也没关系，因为新的快照不会包含
                        // m_array[lowLocal] 处的已删除条目。
                        if (m_source.m_numSnapshotTakers <= 0)
                        {
                            m_array[lowLocal] = default; // 释放对对象的引用。
                        }

                        // 如果当前线程将 m_low 设置为 SEGMENT_SIZE，这意味着当前段变得
                        // 可丢弃，则此线程负责丢弃此段，并重置 m_head
                        if (lowLocal + 1 >= SEGMENT_SIZE)
                        {
                            // 不变性：我们只丢弃当前的 m_head，而不是任何其他段
                            // 在通常情况下，丢弃一个段只是简单地将 m_head 设置为 m_head.m_next
                            // 但有一个特殊情况，即 m_head 和 m_tail 指向队列的同一个且唯一的
                            // 段： 另一个线程 A 正在进行 Enqueue 并发现它需要增长，
                            // 而 *当前* 线程正在执行 *此* Dequeue 操作，并发现它需要
                            // 丢弃当前（且唯一的）段。那么我们需要等待线程 A 完成其
                            // Grow 操作，这就是需要以下 while 循环的原因
                            spinLocal = new SpinWait();
                            while (m_next == null)
                            {
                                spinLocal.SpinOnce();
                            }
                            Contract.Assert(m_source.m_head == this);
                            m_source.m_head = m_next;
                        }
                        return true;
                    }
                    else
                    {
                        // CAS 由于争用而失败：短暂自旋后重试
                        spin.SpinOnce();
                        lowLocal = Low; highLocal = High;
                    }
                }//while 结束
                result = default;
                return false;
            }

            /// <summary>
            /// 尝试查看当前段的首元素
            /// </summary>
            /// <param name="result">保存头部位置的元素返回值，
            /// 如果没有这样的元素，值设置为 default(T)</param>
            /// <returns>如果当前段中有元素，返回 true；否则返回 false</returns>
            internal bool TryPeek(out T result)
            {
                result = default;
                int lowLocal = Low;
                if (lowLocal > High)
                    return false;
                SpinWait spin = new SpinWait();
                while (!m_state[lowLocal].m_value)
                {
                    spin.SpinOnce();
                }
                result = m_array[lowLocal];
                return true;
            }

            /// <summary>
            /// 将当前段的部分或全部添加到一个列表中。
            /// </summary>
            /// <param name="list">要添加到的列表</param>
            /// <param name="start">起始位置</param>
            /// <param name="end">结束位置</param>
            internal void AddToList(List<T> list, int start, int end)
            {
                for (int i = start; i <= end; i++)
                {
                    SpinWait spin = new SpinWait();
                    while (!m_state[i].m_value)
                    {
                        spin.SpinOnce();
                    }
                    list.Add(m_array[i]);
                }
            }

            /// <summary>
            /// 返回当前段头部的位置
            /// 值范围 [0, SEGMENT_SIZE]，如果是 SEGMENT_SIZE，意味着此段已用尽，因此为空
            /// </summary>
            internal int Low
            {
                get
                {
                    return Math.Min(m_low, SEGMENT_SIZE);
                }
            }

            /// <summary>
            /// 返回当前段尾部的逻辑位置      
            /// 值范围 [-1, SEGMENT_SIZE-1]。当它为 -1 时，意味着这是一个新段且尚无元素
            /// </summary>
            internal int High
            {
                get
                {
                    // 如果 m_high > SEGMENT_SIZE，意味着超出范围，我们应该返回
                    // SEGMENT_SIZE-1 作为逻辑位置
                    return Math.Min(m_high, SEGMENT_SIZE - 1);
                }
            }
        }

    }// Segment 类结束

    /// <summary>
    /// volatile bool 的包装结构，请注意结构体本身的副本将不具备 volatile 特性
    /// 例如，volatileBool1 = volatileBool2 这个语句不会包含 volatile 操作，jit 会复制结构体并忽略 volatile
    /// </summary>
    struct VolatileBool
    {
        public VolatileBool(bool value)
        {
            m_value = value;
        }
        public volatile bool m_value;
    }
}