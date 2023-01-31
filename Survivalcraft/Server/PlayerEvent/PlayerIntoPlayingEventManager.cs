using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{
    public interface IPlayerIntoPlayingHandle
    {
        byte FirstLevel { get; }

        void PlayerIntoPlayingEvent(ComponentPlayer componentPlayer);
    }
    public static class PlayerIntoPlayingEventManager
    {
        private static List<IPlayerIntoPlayingHandle> playerIntoPlayingHandleList = new List<IPlayerIntoPlayingHandle>();

        public static void AddObject(IPlayerIntoPlayingHandle handleObject)
        {
            if (playerIntoPlayingHandleList.Contains(handleObject) == false)
            {
                playerIntoPlayingHandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerIntoPlayingHandle handleObject)
        {
            if (playerIntoPlayingHandleList.Contains(handleObject) == true)
            {
                playerIntoPlayingHandleList.Remove(handleObject);
            }
        }

        public static void PlayerIntoPlayingEvent(ComponentPlayer componentPlayer)
        {
            foreach (var handler in playerIntoPlayingHandleList)
            {
                handler.PlayerIntoPlayingEvent(componentPlayer);
            }
        }



    }
}
