#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Event
{
    public interface ICreatureSpawnEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }

        bool Update(SubsystemCreatureSpawn subsystemCreatureSpawn, float dt);

        void InitCreatureTypes(SubsystemCreatureSpawn subsystemCreatureSpawn, List<SubsystemCreatureSpawn.CreatureType> creatureTypes);
    }
    public static class CreatureSpawnEventManager
    {
        private static List<ICreatureSpawnEventHandle> HandleList = new List<ICreatureSpawnEventHandle>();

        public static void AddObject(ICreatureSpawnEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(ICreatureSpawnEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }

        public static bool Update(SubsystemCreatureSpawn subsystemCreatureSpawn, float dt)
        {
            bool pass = true;
            foreach (var handler in HandleList)
            {
                try
                {
                    pass &= handler.Update(subsystemCreatureSpawn, dt);
                }
                catch (Exception e)
                {
                    Log.Warning("CreatureSpawnEventManager.Update:" + e.Message);
                }
            }
            return pass;
        }

        public static void InitCreatureTypes(SubsystemCreatureSpawn subsystemCreatureSpawn, List<SubsystemCreatureSpawn.CreatureType> creatureTypes)
        {
            foreach (var handler in HandleList)
            {
                try
                {
                    handler.InitCreatureTypes(subsystemCreatureSpawn, creatureTypes);
                }
                catch (Exception e)
                {
                    Log.Warning("CreatureSpawnEventManager.InitCreatureTypes:" + e.Message);
                }
            }
        }
    }
}
#endif