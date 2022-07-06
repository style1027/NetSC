using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    public class SubsystemInventories : Subsystem
    {
        private int nextInventoryId = 0;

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
            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentInventoryPackage(id,NetWork.Packages.ComponentInventoryPackage.EventType.QueryErrorInventoryInfo));
            return false;
        }

        public override void Load(ValuesDictionary valuesDictionary)
        {
            base.Load(valuesDictionary);
            nextInventoryId = valuesDictionary.GetValue<int>("NextInventoryIndex");
        }

        public override void Save(ValuesDictionary valuesDictionary)
        {
            base.Save(valuesDictionary);
            valuesDictionary.SetValue("NextInventoryIndex", nextInventoryId);
        }

        public static ComponentNetworkTag AddNetworkTag(Entity entity, ushort id)
        {
            var f = entity.GetType().GetField("m_components", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var components = (List<Component>)f.GetValue(entity);
            var tag = new ComponentNetworkTag(id);
            components.Add(tag);
            return tag;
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
