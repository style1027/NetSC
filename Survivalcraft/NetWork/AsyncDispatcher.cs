using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public static class AsyncDispatcher
    {
        private static List<IEnumerator<bool>> actions = new List<IEnumerator<bool>>();
        private static List<IEnumerator<bool>> toRemove = new List<IEnumerator<bool>>();

        public static void Update()
        {
            var enu = actions.GetEnumerator();
            while (enu.MoveNext())
            {
                if (!enu.Current.MoveNext() || enu.Current.Current)
                {
                    toRemove.Add(enu.Current);
                }
            }
            actions.RemoveAll(e => toRemove.Contains(e));
            toRemove.Clear();
        }

        public static void Dispatch(Func<IEnumerator<bool>> func)
        {
            actions.Add(func());
        }

        public static void Dispatch(IEnumerator<bool> action)
        {
            actions.Add(action);
        }
    }
}
