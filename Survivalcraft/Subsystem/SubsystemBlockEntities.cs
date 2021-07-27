using Engine;
using Game.NetWork;
using GameEntitySystem;
using System.Collections.Generic;
using TemplatesDatabase;

namespace Game
{
	public class SubsystemBlockEntities : Subsystem
	{
		public Dictionary<Point3, ComponentBlockEntity> m_blockEntities = new Dictionary<Point3, ComponentBlockEntity>();

		public ComponentBlockEntity GetBlockEntity(int x, int y, int z)
		{
			m_blockEntities.TryGetValue(new Point3(x, y, z), out ComponentBlockEntity value);
			return value;
		}

		public void CreateBlockEntity(string EntityName, Point3 point)
		{
			if (CommonLib.WorkType != WorkType.Client)
			{
                _ = CreateBlockEntityLogic(EntityName, point);
            }
		}

		public Entity CreateBlockEntityLogic(string EntityName, Point3 point)
		{
			DatabaseObject databaseObject = Project.GameDatabase.Database.FindDatabaseObject(EntityName, Project.GameDatabase.EntityTemplateType, throwIfNotFound: true);
			var valuesDictionary = new ValuesDictionary();
			valuesDictionary.PopulateFromDatabaseObject(databaseObject);
			valuesDictionary.GetValue<ValuesDictionary>("BlockEntity").SetValue("Coordinates", point);
			Entity entity = Project.CreateEntity(valuesDictionary);
            Project.AddEntity(entity);
			return entity;
		}

		public override void OnEntityAdded(Entity entity)
		{
			ComponentBlockEntity componentBlockEntity = entity.FindComponent<ComponentBlockEntity>();
			if (componentBlockEntity != null)
			{
				if (m_blockEntities.ContainsKey(componentBlockEntity.Coordinates))
				{
					componentBlockEntity.Project.RemoveEntity(componentBlockEntity.Entity, true);
				}
				else
				{
					m_blockEntities.Add(componentBlockEntity.Coordinates, componentBlockEntity);
				}
			}
		}

		public override void OnEntityRemoved(Entity entity)
		{
			ComponentBlockEntity componentBlockEntity = entity.FindComponent<ComponentBlockEntity>();
			if (componentBlockEntity != null)
			{
				m_blockEntities.Remove(componentBlockEntity.Coordinates);
			}
		}
	}
}
