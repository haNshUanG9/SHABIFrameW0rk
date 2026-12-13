using System;
using System.Collections;
using System.Collections.Generic;

namespace Net.System
{
    public class HashSetSafe<T> : HashSetEx<T>
    {
        private readonly object SyncRoot = new();

        public HashSetSafe() : base(1) { }

        public HashSetSafe(int capacity) : base(capacity) { }

        public override bool Add(T item)
        {
            lock (SyncRoot) return base.Add(item);
        }

        public override bool Remove(T item)
        {
            lock (SyncRoot) return base.Remove(item);
        }

        public override void Clear()
        {
            lock (SyncRoot) base.Clear();
        }

        public override int RemoveWhere(Predicate<T> match)
        {
            lock (SyncRoot) return base.RemoveWhere(match);
        }

        public override IEnumerator<T> GetEnumerator()
        {
            return new SafeEnumerator(this);
        }

        public struct SafeEnumerator : IEnumerator<T>, IEnumerator
        {
            private readonly HashSetSafe<T> set;
            private int index;
            private T current;

            public readonly T Current => current;
            readonly object IEnumerator.Current => current;

            internal SafeEnumerator(HashSetSafe<T> set)
            {
                this.set = set;
                index = 0;
                current = default;
            }

            public bool MoveNext()
            {
                lock (set.SyncRoot)
                {
                    while (index < set.m_lastIndex)
                    {
                        if (set.m_slots[index].hashCode >= 0)
                        {
                            current = set.m_slots[index].value;
                            index++;
                            return true;
                        }
                        index++;
                    }
                    index = set.m_lastIndex + 1;
                    current = default;
                    return false;
                }
            }

            void IEnumerator.Reset()
            {
                index = 0;
                current = default;
            }

            public void Dispose()
            {
            }
        }
    }
}