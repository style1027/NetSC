using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public static class AsyncDispatcher
    {
        private static List<IEnumerator> actions = new List<IEnumerator>();
        private static List<IEnumerator> toRemove = new List<IEnumerator>();

        public static void Update()
        {
            IEnumerator<IEnumerator> enu = actions.GetEnumerator();
            while (enu.MoveNext())
            {
                if (!enu.Current.MoveNext())
                {
                    toRemove.Add(enu);
                }
            }
            actions.RemoveAll(e => toRemove.Contains(e));
            toRemove.Clear();
        }

        public static void Dispatch(Func<IEnumerator> func)
        {
            actions.Add(func());
        }

        public static void Dispatch(IEnumerator action)
        {
            actions.Add(action);
        }
    }
}
