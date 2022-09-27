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
        private Dictionary<int, IInventory> inventories = new Dictionary<int, IInventory>();


        public int ProduceInventoryId(IInventory inventory)
        {
            for (int i = 1; i < int.MaxValue; i++)
            {
                if (!inventories.ContainsKey(i))
                {
                    inventories.Add(i, inventory);
                    return i;
                }
            }
            throw new Exception("生成箱子ID失败");
        }

        public bool FindInventoryById(int id, Action<IInventory> action = null)
        {
            if (inventories.TryGetValue(id, out var inventory))
            {
                action?.Invoke(inventory);
                return true;
            }
            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(id,NetWork.Packages.ComponentInventoryPackage.EventType.QueryErrorInventoryInfo));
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
                            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(syncItems) { To = c });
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
        }

        public override void Save(ValuesDictionary valuesDictionary)
        {
            base.Save(valuesDictionary);
            valuesDictionary.SetValue("NextInventoryIndex", nextInventoryId);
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
