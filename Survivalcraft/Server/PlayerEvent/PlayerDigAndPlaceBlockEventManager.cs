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

    public interface IPlayerDigAndPlaceHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }
        // 玩家放置方块，返回值确定是否允许放置
        bool PlayerPlaceEvent(ComponentPlayer componentPlayer, Point3 point, int placeBlockValue);

        // 玩家破坏方块，返回值确定是否允许破坏
        bool PlayerDigEvent(ComponentPlayer componentPlayer, Point3 point, int digBlockValue, int toolLevel);

    }
    public static class PlayerDigAndPlaceBlockEventManager
    {
        private static List<IPlayerDigAndPlaceHandle> m_eventObjectList = new List<IPlayerDigAndPlaceHandle>();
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

        public static bool PlayerDigEvent(ComponentPlayer componentPlayer, Point3 point, int digBlockValue, int toolLevel)
        {
            bool isCanDig = true;
            foreach (var handler in m_eventObjectList)
            {
                bool getBool = handler.PlayerDigEvent(componentPlayer, point, digBlockValue, toolLevel);
                if (isCanDig == true)
                {
                    isCanDig = getBool;
                }
            }
            return isCanDig;
        }

        public static void AddObject(IPlayerDigAndPlaceHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == false)
            {
                m_eventObjectList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerDigAndPlaceHandle handleObject)
        {
            if(m_eventObjectList.Contains(handleObject) == true)
            {
                m_eventObjectList.Remove(handleObject);
            }
        }



    }
}

#endif