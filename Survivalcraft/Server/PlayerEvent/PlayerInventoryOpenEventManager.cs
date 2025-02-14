#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{
    public interface IPlayerInventoryOpenHandle
    {
        byte FirstLevel { get; }

        bool PlayerOpenInventoryEvent(PlayerData playerData, IInventory inventory);

        bool PlayerOpenPointInventoryEvent(PlayerData playerData, Point3 point, IInventory inventory);
    }
    public static class PlayerInventoryOpenEventManager
    {
        private static List<IPlayerInventoryOpenHandle> playerInventoryOpenHandleList = new List<IPlayerInventoryOpenHandle>();

        public static void AddObject(IPlayerInventoryOpenHandle handleObject)
        {
            if (playerInventoryOpenHandleList.Contains(handleObject) == false)
            {
                playerInventoryOpenHandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerInventoryOpenHandle handleObject)
        {
            if (playerInventoryOpenHandleList.Contains(handleObject) == true)
            {
                playerInventoryOpenHandleList.Remove(handleObject);
            }
        }


        public static bool PlayerOpenInventoryEvent(PlayerData playerData, IInventory inventory)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryOpenHandleList)
            {
                bool getBool = handler.PlayerOpenInventoryEvent(playerData, inventory);
                if (isCanUse == true)
                {
                    isCanUse = getBool;
                }
            }
            return isCanUse;
        }

        public static bool PlayerOpenPointInventoryEvent(PlayerData playerData, Point3 point, IInventory inventory)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryOpenHandleList)
            {
                bool getBool = handler.PlayerOpenPointInventoryEvent(playerData, point, inventory);
                if (isCanUse == true)
                {
                    isCanUse = getBool;
                }
            }
            return isCanUse;
        }

    }
}

#endif