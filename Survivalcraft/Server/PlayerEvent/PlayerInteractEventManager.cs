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

    public interface PlayerInteractEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        // 玩家交互事件
        bool PlayerInteractEvent(ComponentPlayer componentPlayer, CellFace cellFace);
        // 玩家使用事件
        bool PlayerUseEvent(ComponentPlayer componentPlayer, object raycast, int activeBlockValue);
        // 玩家击打事件
        bool PlayerHitEvent(ComponentPlayer componentPlayer, ComponentBody componentBody, Vector3 hitPoint, Vector3 hitDirection);
        // 玩家瞄准事件
        bool PlayerAimEvent(ComponentPlayer componentPlayer, int activeBlockValue, Ray3 aim, AimState state);

    }
    public static class PlayerInteractEventManager
    {
        private static List<PlayerInteractEventHandle> m_eventObjectList = new List<PlayerInteractEventHandle>();
        public static bool PlayerInteractEvent(ComponentPlayer componentPlayer, CellFace cellFace)
        {
            bool pass = true;
            foreach(var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.PlayerInteractEvent(componentPlayer, cellFace);
                }
                catch(Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.PlayerInteractEvent:" + e.Message);
                }
            }
            return pass;
        }

        public static bool PlayerUseEvent(ComponentPlayer componentPlayer, object raycast, int activeBlockValue)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.PlayerUseEvent(componentPlayer, raycast, activeBlockValue);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.PlayerUseEvent:" + e.Message);
                }
            }
            return pass;
        }

        public static bool PlayerHitEvent(ComponentPlayer componentPlayer, ComponentBody componentBody, Vector3 hitPoint, Vector3 hitDirection)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.PlayerHitEvent(componentPlayer, componentBody, hitPoint, hitDirection);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.PlayerHitEvent:" + e.Message);
                }
            }
            return pass;
        }

        public static bool PlayerAimEvent(ComponentPlayer componentPlayer, int activeBlockValue, Ray3 aim, AimState state)
        {
            bool pass = true;
            foreach (var handler in m_eventObjectList)
            {
                try
                {
                    pass &= handler.PlayerAimEvent(componentPlayer, activeBlockValue, aim, state);
                }
                catch (Exception e)
                {
                    Log.Warning("PlayerInteractEventManager.PlayerAimEvent:" + e.Message);
                }
            }
            return pass;
        }

        public static void AddObject(PlayerInteractEventHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == false)
            {
                m_eventObjectList.Add(handleObject);
            }
        }

        public static void RemoveObject(PlayerInteractEventHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == true)
            {
                m_eventObjectList.Remove(handleObject);
            }
        }
    }
}
#endif