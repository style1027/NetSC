#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{

    public interface IPlayerBreakAndPlaceHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        // 玩家放置方块，返回值确定是否允许放置
        bool PlayerPlaceEvent(ComponentPlayer componentPlayer, Point3 point, int placeBlockValue);

        // 玩家破坏方块，返回值确定是否允许破坏
        bool PlayerBreakEvent(ComponentPlayer componentPlayer, Point3 point, int digBlockValue, int toolLevel);

    }
    public static class PlayerBreakAndPlaceBlockEventManager
    {
        private static List<IPlayerBreakAndPlaceHandle> m_eventObjectList = new List<IPlayerBreakAndPlaceHandle>();
        public static bool PlayerPlaceEvent(ComponentPlayer componentPlayer, Point3 point, int placeBlockValue)
        {
            bool isCanPlace = true;
            foreach(var handler in m_eventObjectList)
            {
                bool getBool = handler.PlayerPlaceEvent(componentPlayer, point, placeBlockValue);
                if(isCanPlace == true)
                {
                    isCanPlace = getBool;
                }
            }
            return isCanPlace;
        }

        public static bool PlayerBreakEvent(ComponentPlayer componentPlayer, Point3 point, int digBlockValue, int toolLevel)
        {
            bool isCanDig = true;
            foreach (var handler in m_eventObjectList)
            {
                bool getBool = handler.PlayerBreakEvent(componentPlayer, point, digBlockValue, toolLevel);
                if (isCanDig == true)
                {
                    isCanDig = getBool;
                }
            }
            return isCanDig;
        }

        public static void AddObject(IPlayerBreakAndPlaceHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == false)
            {
                m_eventObjectList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerBreakAndPlaceHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == true)
            {
                m_eventObjectList.Remove(handleObject);
            }
        }



    }
}

#endif