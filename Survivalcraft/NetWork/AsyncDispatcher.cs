using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public static class AsyncDispatcher
    {
        private static List<ITask> actions = new List<ITask>();
        private static List<ITask> toRemove = new List<ITask>();

        public interface ITask
        {
            bool Update();
        }

        public class WaitUntil : ITask
        {
            Func<bool> predicate;
            Action action;

            public WaitUntil(Func<bool> predicate, Action action)
            {
                this.predicate = predicate;
                this.action = action;
            }

            public bool Update()
            {
                if (predicate())
                {
                    action?.Invoke();
                    return true;
                }
                return false;
            }
        }

        public class SimpleTask : ITask
        {
            Action action;

            public SimpleTask(Action action)
            {
                this.action = action;
            }

            public bool Update()
            {
                action?.Invoke();
                return true;
            }
        }

        public class RepeatTask : ITask
        {
            Func<bool> func;

            public RepeatTask(Func<bool> func)
            {
                this.func = func;
            }

            public bool Update()
            {
                return func();
            }
        }

        public class Task : ITask
        {
            IEnumerator<bool> generator;
            Task next;

            public Task(IEnumerator<bool> generator)
            {
                this.generator = generator;
            }

            public bool Update()
            {
                if (!generator.MoveNext() || generator.Current)
                {
                    if (next != null)
                    {
                        generator = next.generator;
                        next = next.next;
                    }
                    else
                    {
                        return true;
                    }
                }
                return false;
            }

            public Task ContinueWith(IEnumerator<bool> generator)
            {
                next = new Task(generator);
                return next;
            }
        }

        public static void Update()
        {
            if (ScreensManager.CurrentScreen == null) return;
            foreach (var tsk in actions)
            {
                try
                {
                    if (tsk.Update())
                    {
                        toRemove.Add(tsk);
                        break;
                    }
                }
                catch
                {
                    toRemove.Add(tsk);
                    break;
                }
            }
            actions.RemoveAll(e => toRemove.Contains(e));
            toRemove.Clear();
        }

        public static void Dispatch(Action action)
        {
            actions.Add(new SimpleTask(action));
        }

        public static void Dispatch(Func<IEnumerator<bool>> func)
        {
            Dispatch(func());
        }

        public static void Dispatch(IEnumerator<bool> action)
        {
            Dispatch(new Task(action));
        }

        public static void Dispatch(Func<bool> func)
        {
            Dispatch(new RepeatTask(func));
        }

        public static void Dispatch(ITask task)
        {
            actions.Add(task);
        }
    }
}
