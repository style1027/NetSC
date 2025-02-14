#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Event
{
    public interface ICreatureHealthEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }

        bool Heal(ComponentHealth componentHealth, float amount);

        bool Injure(ComponentHealth componentHealth, float amount, ComponentCreature attacker, string cause);
    }
    public static class CreatureHealthEventManager
    {
        private static List<ICreatureHealthEventHandle> HandleList = new List<ICreatureHealthEventHandle>();

        public static void AddObject(ICreatureHealthEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(ICreatureHealthEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }

        public static bool Heal(ComponentHealth componentHealth, float amount)
        {
            bool pass = true;
            foreach (var handler in HandleList)
            {
                try
                {
                    pass &= handler.Heal(componentHealth, amount);
                }
                catch (Exception e)
                {
                    Log.Warning("CreatureHealthEventManager.Heal:" + e.Message);
                }
            }
            return pass;
        }

        public static bool Injure(ComponentHealth componentHealth, float amount, ComponentCreature attacker, string cause)
        {
            bool pass = true;
            foreach (var handler in HandleList)
            {
                try
                {
                    pass &= handler.Injure(componentHealth, amount, attacker, cause);
                }
                catch (Exception e)
                {
                    Log.Warning("CreatureHealthEventManager.Injure:" + e.Message);
                }
            }
            return pass;
        }
    }
}
#endif