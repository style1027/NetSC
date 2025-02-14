#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.PlayerEvent
{
    public interface IPlayerInventoryHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }

        bool PlayerDrop(ComponentPlayer componentPlayer);

        bool PlayerDrapDrop(ComponentPlayer componentPlayer, Vector3 worldPos, InventoryDragData inventoryDragData, int count);

        bool PlayerHandleMoveItem(ComponentPlayer componentPlayer, IInventory sourceInventory, int sourceSlotIndex, IInventory targetInventory, int targetSlotIndex, int count);

        bool PlayerHandleDragDrop(ComponentPlayer componentPlayer, IInventory sourceInventory, int sourceSlotIndex, DragMode dragMode, IInventory targetInventory, int targetSlotIndex, bool processingOnly);

    }
    public static class PlayerInventoryEventManager
    {
        private static List<IPlayerInventoryHandle> playerInventoryHandleList = new List<IPlayerInventoryHandle>();

        public static void AddObject(IPlayerInventoryHandle handleObject)
        {
            if (playerInventoryHandleList.Contains(handleObject) == false)
            {
                playerInventoryHandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IPlayerInventoryHandle handleObject)
        {
            if (playerInventoryHandleList.Contains(handleObject) == true)
            {
                playerInventoryHandleList.Remove(handleObject);
            }
        }

        public static bool PlayerDrop(ComponentPlayer componentPlayer)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryHandleList)
            {
                bool getBool = handler.PlayerDrop(componentPlayer);

                if (isCanUse == true)
                {
                    isCanUse = getBool;
                }
            }
            return isCanUse;
        }

        public static bool PlayerDrapDrop(ComponentPlayer componentPlayer, Vector3 worldPos, InventoryDragData inventoryDragData, int count)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryHandleList)
            {
                bool getBool = handler.PlayerDrapDrop(componentPlayer, worldPos, inventoryDragData, count);

                if (isCanUse == true)
                {
                    isCanUse = getBool;
                }
            }
            return isCanUse;
        }

        public static bool PlayerHandleMoveItem(ComponentPlayer componentPlayer, IInventory sourceInventory, int sourceSlotIndex, IInventory targetInventory, int targetSlotIndex, int count)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryHandleList)
            {
                bool getBool = handler.PlayerHandleMoveItem(componentPlayer, sourceInventory, sourceSlotIndex, targetInventory, targetSlotIndex, count);

                if (isCanUse == true)
                {
                    isCanUse = getBool;
                }
            }
            return isCanUse;
        }

        public static bool PlayerHandleDragDrop(ComponentPlayer componentPlayer, IInventory sourceInventory, int sourceSlotIndex, DragMode dragMode, IInventory targetInventory, int targetSlotIndex, bool processingOnly)
        {
            bool isCanUse = true;
            foreach (var handler in playerInventoryHandleList)
            {
                bool getBool = handler.PlayerHandleDragDrop(componentPlayer, sourceInventory, sourceSlotIndex, dragMode, targetInventory, targetSlotIndex, processingOnly);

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