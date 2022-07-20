using System;
using System.Collections.Generic;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    public class SubsystemInventories : Subsystem
    {
        private int nextInventoryId = 0;
        public static Dictionary<IInventory, List<int>> syncItems = new Dictionary<IInventory, List<int>>();
        public static int Generation = 0;
        private Dictionary<int, IInventory> inventories = new Dictionary<int, IInventory>();


        public int ProduceInventoryId()
        {
            return ++nextInventoryId;
        }

        public bool FindInventoryById(int id, Action<IInventory> action = null)
        {
            if (inventories.TryGetValue(id, out var inventory))
            {
                action?.Invoke(inventory);
                return true;
            }
            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(id, NetWork.Packages.ComponentInventoryPackage.EventType.QueryErrorInventoryInfo));
            return false;
        }
        public static void pushSyncItem(IInventory inventory, int slotIndex)
        {
            if (!syncItems.TryGetValue(inventory, out var list))
            {
                list = new List<int>();
                syncItems.Add(inventory, list);
            }
            if (!list.Contains(slotIndex)) list.Add(slotIndex);
        }
        public static void flushSyncItems()
        {
            if (syncItems.Count > 0)
            {
                if (NetWork.CommonLib.WorkType == NetWork.WorkType.Client)
                {
                    NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(syncItems));
                }
                else
                {
                    foreach (var c in NetWork.CommonLib.Net.Peers)
                    {
                        if (c.PlayerData != null)
                        {
                            ++c.PlayerData.InventoryGeneration;
                            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(syncItems, c.PlayerData.InventoryGeneration) { To = c });
                        }
                    }
                }
                syncItems.Clear();
            }
        }
        public override void Load(ValuesDictionary valuesDictionary)
        {
            base.Load(valuesDictionary);
            nextInventoryId = valuesDictionary.GetValue("NextInventoryIndex", 0);
            Generation = valuesDictionary.GetValue("Generation", 0);
        }

        public override void Save(ValuesDictionary valuesDictionary)
        {
            base.Save(valuesDictionary);
            valuesDictionary.SetValue("NextInventoryIndex", nextInventoryId);
            valuesDictionary.SetValue("Generation", Generation);
        }

        public override void OnEntityAdded(Entity entity)
        {
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories[i.Id] = i;
            }
        }

        public override void OnEntityRemoved(Entity entity)
        {
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories.Remove(i.Id);
            }
        }
    }
}
