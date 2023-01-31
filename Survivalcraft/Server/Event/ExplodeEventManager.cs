#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Event
{
    public interface IExplodeEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        void Explode(int x, int y, int z, ref float pressure, bool isIncendiary, bool noExplosionSound, PlayerData miner);
    }
    public static class ExplodeEventManager
    {
        private static List<IExplodeEventHandle> HandleList = new List<IExplodeEventHandle>();

        public static void AddObject(IExplodeEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IExplodeEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }


        public static void Explode(int x, int y, int z,ref float pressure, bool isIncendiary, bool noExplosionSound, PlayerData miner)
        {
            foreach (var handler in HandleList)
            {
                handler.Explode(x,y,z,ref pressure, isIncendiary, noExplosionSound, miner);
            }
        }

    }
}

#endif 