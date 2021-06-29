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
                //int cid = 0;
                //if (inventoryBase != null) cid = inventoryBase.Id;
                //CommonLib.SendOpratePackage(CommonLib.SerializeBlockEntity(EntityName,point,inventoryBase!=null,cid),CommonLib.PackageFlag.BlockEntity);
                // TODO: block entity
                //CommonLib.SendOpratePackage(CommonLib.SerializeEntityResponse(e), CommonLib.PackageFlag.RequestEntityResponse);
            }
		}

		public Entity CreateBlockEntityLogic(string EntityName, Point3 point)
		{
			DatabaseObject databaseObject = base.Project.GameDatabase.Database.FindDatabaseObject(EntityName, base.Project.GameDatabase.EntityTemplateType, throwIfNotFound: true);
			ValuesDictionary valuesDictionary = new ValuesDictionary();
			valuesDictionary.PopulateFromDatabaseObject(databaseObject);
			valuesDictionary.GetValue<ValuesDictionary>("BlockEntity").SetValue("Coordinates", point);
			Entity entity = base.Project.CreateEntity(valuesDictionary);
			base.Project.AddEntity(entity);
			return entity;
		}

		public override void OnEntityAdded(Entity entity)
		{
			ComponentBlockEntity componentBlockEntity = entity.FindComponent<ComponentBlockEntity>();
			if (componentBlockEntity != null)
			{
				m_blockEntities.Add(componentBlockEntity.Coordinates, componentBlockEntity);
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
