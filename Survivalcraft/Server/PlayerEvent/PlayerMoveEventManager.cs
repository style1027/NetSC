#if NOGUI


using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{
    public interface IPlayerMoveHandle
    {
        byte FirstLevel { get; }

        bool PlayerMoveEvent(ComponentPlayer componentPlayer, Vector3 position);
    }

    public static class PlayerMoveEventManager
    {
        private static List<IPlayerMoveHandle> playerMoveHandleList = new List<IPlayerMoveHandle>();

        public static void AddObject(IPlayerMoveHandle handleObject)
        {
            if (playerMoveHandleList.Contains(handleObject) == false)
            {
                playerMoveHandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerMoveHandle handleObject)
        {
            if (playerMoveHandleList.Contains(handleObject) == true)
            {
                playerMoveHandleList.Remove(handleObject);
            }
        }

        public static bool PlayerMoveEvent(ComponentPlayer componentPlayer, Vector3 positionl)
        {
            bool isCanDig = true;
            foreach (var handler in playerMoveHandleList)
            {
                bool getBool = handler.PlayerMoveEvent(componentPlayer, positionl);
                if (isCanDig == true)
                {
                    isCanDig = getBool;
                }
            }
            return isCanDig;
        }




    }
}


#endif