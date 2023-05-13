#if NOGUI
using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{

    public interface IPlayerInteractEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        // 玩家交互事件
        bool Interact(ComponentPlayer componentPlayer, CellFace cellFace);
        // 玩家使用事件
        bool Use(ComponentPlayer componentPlayer, object raycast, int activeBlockValue);
        // 玩家击打事件
        bool Hit(ComponentPlayer componentPlayer, ComponentBody componentBody, Vector3 hitPoint, Vector3 hitDirection);
        // 玩家瞄准事件
        bool Aim(ComponentPlayer componentPlayer, int activeBlockValue, Ray3 aim, AimState state);

    }
    public static class PlayerInteractEventManager
    {
        private static List<IPlayerInteractEventHandle> m_eventObjectList = new List<IPlayerInteractEventHandle>();
        public static bool Interact(ComponentPlayer componentPlayer, CellFace cellFace)
        {
            bool pass = true;
            foreach(var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.Interact(componentPlayer, cellFace);
                }
                catch(Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.Interact:" + e.Message);
                }
            }
            return pass;
        }

        public static bool Use(ComponentPlayer componentPlayer, object raycast, int activeBlockValue)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.Use(componentPlayer, raycast, activeBlockValue);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.Use:" + e.Message);
                }
            }
            return pass;
        }

        public static bool Hit(ComponentPlayer componentPlayer, ComponentBody componentBody, Vector3 hitPoint, Vector3 hitDirection)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.Hit(componentPlayer, componentBody, hitPoint, hitDirection);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.Hit:" + e.Message);
                }
            }
            return pass;
        }

        public static bool Aim(ComponentPlayer componentPlayer, int activeBlockValue, Ray3 aim, AimState state)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.Aim(componentPlayer, activeBlockValue, aim, state);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.Aim:" + e.Message);
                }
            }
            return pass;
        }

        public static void AddObject(IPlayerInteractEventHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == false)
            {
                m_eventObjectList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerInteractEventHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == true)
            {
                m_eventObjectList.Remove(handleObject);
            }
        }
    }
}
#endif