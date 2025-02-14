using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TerminalEntryCore
{
    public class DropOutList<T>
    {
        T[] data;
        int head;
        int tail;
        int current;
        bool isEmpty = true;
        
        public DropOutList(int size)
        {
            data = new T[size];
        }

        public bool Forward(out T res)
        {
            if (tail == current || isEmpty)
            {
                res = default;
                return false;
            }
            else
            {
                current = (current + 1) % data.Length;
                res = data[current];
                return true;
            }
        }

        public bool Backward(out T res)
        {
            if (head == current || isEmpty)
            {
                res = default;
                return false;
            }
            else
            {
                current = (current - 1) % data.Length;
                res = data[current];
                return true;
            }
        }

        public bool Current(out T res)
        {
            if (isEmpty)
            {
                res = default;
                return false;
            }
            else
            {
                res = data[current];
                return true;
            }
        }

        public void Put(T value)
        {
            if (isEmpty)
            {
                data[tail] = value;
                isEmpty = false;
            }
            else
            {
                tail = (tail + 1) % data.Length;
                current = tail;
                if (tail == head)
                {
                    head = (head + 1) % data.Length;
                }
                data[current] = value;
            }
        }
    }
}
