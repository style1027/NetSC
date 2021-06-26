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
        private int nextInventoryId;
        private Dictionary<int, IInventory> inventories = new Dictionary<int, IInventory>();

        public int ProduceInventoryId()
        {
            return nextInventoryId++;
        }

        public bool FindInventoryById(int id, out IInventory inventory)
        {
            inventory = inventories.ContainsKey(id) ? inventories[id] : null;
            return inventory != null;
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

        public override void OnEntityAdded(Entity entity)
        {
            base.OnEntityAdded(entity);
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories[i.Id] = i;
            }
        }

        public override void OnEntityRemoved(Entity entity)
        {
            base.OnEntityRemoved(entity);
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories.Remove(i.Id);
            }
        }


    }
}
