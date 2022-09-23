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
            for (int i = 0; i < int.MaxValue; i++)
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
            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(id));
            return false;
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
