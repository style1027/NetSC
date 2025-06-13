using System;
using System.Collections;
using System.Collections.Generic;

namespace Engine
{
    public struct ReadOnlyList<T> : IList<T>, ICollection<T>, IEnumerable<T>, IEnumerable
    {
        public struct Enumerator : IEnumerator<T>, IDisposable, IEnumerator
        {
            private IList<T> m_list;
            private int m_index;

            // 添加边界检查
            public T Current
            {
                get
                {
                    if (m_index < 0 || m_index >= m_list.Count)
                    {
                        throw new InvalidOperationException("Enumerator is not positioned on a valid element.");
                    }
                    return m_list[m_index];
                }
            }

            // 添加边界检查
            object IEnumerator.Current
            {
                get
                {
                    if (m_index < 0 || m_index >= m_list.Count)
                    {
                        throw new InvalidOperationException("Enumerator is not positioned on a valid element.");
                    }
                    return m_list[m_index];
                }
            }

            public Enumerator(IList<T> list)
            {
                m_list = list;
                m_index = -1; // 初始状态为未定位
            }

            public void Dispose()
            {
                // 无需释放资源
            }

            public bool MoveNext()
            {
                // 增加索引并检查是否超出范围
                return ++m_index < m_list.Count;
            }

            public void Reset()
            {
                m_index = -1; // 重置为未定位状态
            }
        }

        private IList<T> m_list;

        private static ReadOnlyList<T> m_empty = new ReadOnlyList<T>(new T[0]);

        public static ReadOnlyList<T> Empty => m_empty;

        public T this[int index]
        {
            get
            {
                return m_list[index];
            }
            set
            {
                throw new NotSupportedException("List is readonly.");
            }
        }

        public int Count => m_list.Count;

        public bool IsReadOnly => true;

        public ReadOnlyList(IList<T> list)
        {
            m_list = list;
        }

        public Enumerator GetEnumerator()
        {
            return new Enumerator(m_list);
        }

        public int IndexOf(T item)
        {
            return m_list.IndexOf(item);
        }

        public T Find(Predicate<T> match)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match), "Invalid Predicate");
            }

            for (int i = 0; i < Count; i++)
            {
                if (match(m_list[i]))
                {
                    return m_list[i];
                }
            }
            return default(T);
        }

        public void Insert(int index, T item)
        {
            throw new NotSupportedException("List is readonly.");
        }

        public void RemoveAt(int index)
        {
            throw new NotSupportedException("List is readonly.");
        }

        public void Add(T item)
        {
            throw new NotSupportedException("List is readonly.");
        }

        public void Clear()
        {
            throw new NotSupportedException("List is readonly.");
        }

        public bool Contains(T item)
        {
            return m_list.Contains(item);
        }

        public void CopyTo(T[] array, int arrayIndex)
        {
            m_list.CopyTo(array, arrayIndex);
        }

        public bool Remove(T item)
        {
            throw new NotSupportedException("List is readonly.");
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            return new Enumerator(m_list);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return new Enumerator(m_list);
        }
    }
}
