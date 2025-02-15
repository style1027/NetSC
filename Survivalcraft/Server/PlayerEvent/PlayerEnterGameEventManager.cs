#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{
    public interface IPlayerEnterGameEventHandle
    {
        byte FirstLevel { get; }

        void PlayerEnter(PlayerData playerData);

        void PlayerLeave(PlayerData playerData);
    }
    public static class PlayerEnterGameEventManager
    {
        private static List<IPlayerEnterGameEventHandle> m_eventObjectList = new List<IPlayerEnterGameEventHandle>();

        public static void AddObject(IPlayerEnterGameEventHandle handleObject)
        {
            if (m_eventObjectList.Contains(handleObject) == false)
            {
                m_eventObjectList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerEnterGameEventHandle handleObject)
        {
            if (m_eventObjectList.Contains(handleObject) == true)
            {
                m_eventObjectList.Remove(handleObject);
            }
        }

        public static void PlayerEnter(PlayerData playerData)
        {
            foreach (var handler in m_eventObjectList)
            {
                handler.PlayerEnter(playerData);
            }
        }

        public static void PlayerLeave(PlayerData playerData)
        {
            foreach (var handler in m_eventObjectList)
            {
                handler.PlayerLeave(playerData);
            }
        }
    }
}

#endif