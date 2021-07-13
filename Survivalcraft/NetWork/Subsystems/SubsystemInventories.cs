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

        private ushort nextEntityId = 0;
        private Dictionary<ushort, Entity> entities = new Dictionary<ushort, Entity>();

        public int ProduceInventoryId()
        {
            return nextInventoryId++;
        }

        public ushort ProduceEntityId()
        {
            ushort result = nextEntityId++;
            while (entities.ContainsKey(result))
            {
                result = nextEntityId++;
            }
            return result;
        }

        public bool FindInventoryById(int id, out IInventory inventory)
        {
            inventory = inventories.ContainsKey(id) ? inventories[id] : null;
            return inventory != null;
        }

        public Entity FindEntityById(ushort id)
        {
            if (entities.ContainsKey(id))
            {
                return entities[id];
            }
            return null;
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
            base.OnEntityAdded(entity);
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories[i.Id] = i;
            }

            if (NetWork.CommonLib.WorkType != NetWork.WorkType.Local)
            {
                var tag = entity.FindComponent<ComponentNetworkTag>();
                if (tag == null)
                {
                    if (NetWork.CommonLib.WorkType != NetWork.WorkType.Client)
                    {
                        tag = AddNetworkTag(entity, ProduceEntityId());
                    }
                    else
                    {
                        Engine.Log.Information("removing entity as client: " + entity.ValuesDictionary.DatabaseObject.Name);
                        Project.RemoveEntity(entity, true);
                        return;
                    }
                }
                entities.Add(tag.Id, entity);
#if ENTITY_STAT
                Engine.Log.Debug($"adding entity {entity.ValuesDictionary.DatabaseObject.Name} with id {tag.Id}");
#endif
            }
        }

        public override void OnEntityRemoved(Entity entity)
        {
            base.OnEntityRemoved(entity);
            foreach (IInventory i in entity.FindComponents<IInventory>())
            {
                inventories.Remove(i.Id);
            }
            var tag = entity.FindComponent<ComponentNetworkTag>();
            if (tag != null)
            {
                entities.Remove(tag.Id);
            }
        }
    }
}
