using Engine;
using GameEntitySystem;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using TemplatesDatabase;
using Game.NetWork;
namespace Game
{
	public abstract class ComponentInventoryBase : Component, IInventory
	{
		public class Slot
		{
			public int Value;

			public int Count;
		}

		public List<Slot> m_slots = new List<Slot>();

		public Random m_random = new Random();

		Project IInventory.Project => base.Project;

		public int Id { get; private set; }

		public virtual int SlotsCount => m_slots.Count;

		public virtual int VisibleSlotsCount
		{
			get
			{
				return SlotsCount;
			}
			set
			{
			}
		}

		public virtual int ActiveSlotIndex
		{
			get
			{
				return -1;
			}
			set
			{
			}
		}

		public byte Generation;

		public static int FindAcquireSlotForItem(IInventory inventory, int value)
		{
			for (int i = 0; i < inventory.SlotsCount; i++)
			{
				if (inventory.GetSlotCount(i) > 0 && inventory.GetSlotValue(i) == value && inventory.GetSlotCount(i) < inventory.GetSlotCapacity(i, value))
				{
					return i;
				}
			}
			for (int j = 0; j < inventory.SlotsCount; j++)
			{
				if (inventory.GetSlotCount(j) == 0 && inventory.GetSlotCapacity(j, value) > 0)
				{
					return j;
				}
			}
			return -1;
		}

		public static int AcquireItems(IInventory inventory, int value, int count)
		{
			//收集物品，服务器处理，返回数据给客户端
			if (CommonLib.WorkType != WorkType.Client)
			{
				return AcquireItemsLogic(inventory,value,count) ;
			}
			return 0;
		}

		public static int AcquireItemsLogic(IInventory inventory, int value, int count) {

			while (count > 0)
			{
				int num = FindAcquireSlotForItem(inventory, value);
				if (num < 0)
				{
					break;
				}
				inventory.AddNetSlotItems(num, value, 1);
				count--;
			}
			return count;
		}
		public ComponentPlayer FindInteractingPlayer()
		{
			ComponentPlayer componentPlayer = base.Entity.FindComponent<ComponentPlayer>();
			if (componentPlayer == null)
			{
				ComponentBlockEntity componentBlockEntity = base.Entity.FindComponent<ComponentBlockEntity>();
				if (componentBlockEntity != null)
				{
					Vector3 position = new Vector3(componentBlockEntity.Coordinates);
					componentPlayer = base.Project.FindSubsystem<SubsystemPlayers>(throwOnError: true).FindNearestPlayer(position);
				}
			}
			return componentPlayer;
		}


		public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
		{
			Id = valuesDictionary.GetValue("Id", -1);
			if (Id == -1) Id = Project.FindSubsystem<SubsystemInventories>().ProduceInventoryId();
			int value = valuesDictionary.GetValue<int>("SlotsCount");
			for (int i = 0; i < value; i++)
			{
				m_slots.Add(new Slot());
			}
			ValuesDictionary value2 = valuesDictionary.GetValue<ValuesDictionary>("Slots");
			for (int j = 0; j < m_slots.Count; j++)
			{
				ValuesDictionary value3 = value2.GetValue<ValuesDictionary>("Slot" + j.ToString(CultureInfo.InvariantCulture), null);
				if (value3 != null)
				{
					Slot slot = m_slots[j];
					slot.Value = value3.GetValue<int>("Contents");
					slot.Count = value3.GetValue<int>("Count");
				}
			}
			Generation = valuesDictionary.GetValue("Generation", (byte)0);
		}

		public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
		{
			ValuesDictionary valuesDictionary2 = new ValuesDictionary();
			valuesDictionary.SetValue("Slots", valuesDictionary2);
			valuesDictionary.SetValue("Id", Id);
			for (int i = 0; i < m_slots.Count; i++)
			{
				Slot slot = m_slots[i];
				if (slot.Count > 0)
				{
					ValuesDictionary valuesDictionary3 = new ValuesDictionary();
					valuesDictionary2.SetValue("Slot" + i.ToString(CultureInfo.InvariantCulture), valuesDictionary3);
					valuesDictionary3.SetValue("Contents", slot.Value);
					valuesDictionary3.SetValue("Count", slot.Count);
				}
			}
			valuesDictionary.SetValue("Generation", Generation);
		}

		public virtual int GetSlotValue(int slotIndex)
		{
			if (slotIndex >= 0 && slotIndex < m_slots.Count)
			{
				if (m_slots[slotIndex].Count <= 0)
				{
					return 0;
				}
				return m_slots[slotIndex].Value;
			}
			return 0;
		}

		public virtual int GetSlotCount(int slotIndex)
		{
			if (slotIndex >= 0 && slotIndex < m_slots.Count)
			{
				return m_slots[slotIndex].Count;
			}
			return 0;
		}

		public virtual int GetSlotCapacity(int slotIndex, int value)
		{
			if (slotIndex >= 0 && slotIndex < m_slots.Count)
			{
				return BlocksManager.Blocks[Terrain.ExtractContents(value)].MaxStacking;
			}
			return 0;
		}

		public virtual int GetSlotProcessCapacity(int slotIndex, int value)
		{
			int slotCount = GetSlotCount(slotIndex);
			int slotValue = GetSlotValue(slotIndex);
			if (slotCount > 0 && slotValue != 0)
			{
				SubsystemBlockBehavior[] blockBehaviors = base.Project.FindSubsystem<SubsystemBlockBehaviors>(throwOnError: true).GetBlockBehaviors(Terrain.ExtractContents(slotValue));
				for (int i = 0; i < blockBehaviors.Length; i++)
				{
					int processInventoryItemCapacity = blockBehaviors[i].GetProcessInventoryItemCapacity(this, slotIndex, value);
					if (processInventoryItemCapacity > 0)
					{
						return processInventoryItemCapacity;
					}
				}
			}
			return 0;
		}

		public virtual void ProcessSlotItems(int slotIndex, int value, int count, int processCount, out int processedValue, out int processedCount)
		{
			int slotCount = GetSlotCount(slotIndex);
			int slotValue = GetSlotValue(slotIndex);
			if (slotCount > 0 && slotValue != 0)
			{
				SubsystemBlockBehavior[] blockBehaviors = base.Project.FindSubsystem<SubsystemBlockBehaviors>(throwOnError: true).GetBlockBehaviors(Terrain.ExtractContents(slotValue));
				foreach (SubsystemBlockBehavior subsystemBlockBehavior in blockBehaviors)
				{
					int processInventoryItemCapacity = subsystemBlockBehavior.GetProcessInventoryItemCapacity(this, slotIndex, value);
					if (processInventoryItemCapacity > 0)
					{
						subsystemBlockBehavior.ProcessInventoryItem(this, slotIndex, value, count, MathUtils.Min(processInventoryItemCapacity, processCount), out processedValue, out processedCount);
						return;
					}
				}
			}
			processedValue = value;
			processedCount = count;
			// TODO: process
			//CommonLib.SendOpratePackage(CommonLib.SerializeProcessSlotItems(Id, slotIndex, value, count, processCount), CommonLib.PackageFlag.ProcessSlotItems);
		}

		public virtual void ProcessNetSlotItems(int slotIndex, int value, int count, int processCount)
		{
			int slotCount = GetSlotCount(slotIndex);
			int slotValue = GetSlotValue(slotIndex);
			if (slotCount > 0 && slotValue != 0)
			{
				SubsystemBlockBehavior[] blockBehaviors = base.Project.FindSubsystem<SubsystemBlockBehaviors>(throwOnError: true).GetBlockBehaviors(Terrain.ExtractContents(slotValue));
				foreach (SubsystemBlockBehavior subsystemBlockBehavior in blockBehaviors)
				{
					int processInventoryItemCapacity = subsystemBlockBehavior.GetProcessInventoryItemCapacity(this, slotIndex, value);
					if (processInventoryItemCapacity > 0)
					{
						int processedValue,processedCount;
						subsystemBlockBehavior.ProcessInventoryItem(this, slotIndex, value, count, MathUtils.Min(processInventoryItemCapacity, processCount), out processedValue, out processedCount);
						return;
					}
				}
			}
		}

		private void WriteSlotState(LiteNetLib.Utils.NetDataWriter w, int index)
		{
			var slot = m_slots[index];
			w.Put(Id);
			w.Put(index);
			w.Put(slot.Value);
			w.Put(slot.Count);
			w.Put(Generation);
		}

		private void OnSlotChanged(int index)
		{
			Log.Information($"slot changed: {Id}, {index}, {m_slots[index].Value}, {m_slots[index].Count}");
			Generation++;
			if (CommonLib.MType == CommonLib.MType_Client)
			{
				var package = CommonLib.Net.MakePackage(PackageFlag.ChangeInventorySlotRequest, w => WriteSlotState(w, index));
				CommonLib.Net.SendPackage(package);
            }
			else
			{
				var package = CommonLib.Net.MakePackage(PackageFlag.ChangeInventorySlot, w => WriteSlotState(w, index));
				CommonLib.Net.SendPackageToAll(package);
            }
        }

		private bool NetChangeSlot(int index, int value, int count, byte generation, bool force)
		{
			Log.Information($"slot net changed: {Id}, {index}, {m_slots[index].Value}, {m_slots[index].Count}");
			if (force || generation == (byte)((Generation + 1) & 255))
            {
				var slot = m_slots[index];
				slot.Value = value;
				slot.Count = count;
				Generation = generation;
				return true;
			}
			return false;
        }

		public static void RecieveSlotChange(Package p)
        {
			var r = p.Reader;
			int id = r.GetInt();
			if (GameManager.Project.FindSubsystem<SubsystemInventories>().FindInventoryById(id, out IInventory inv))
            {
				var comInv = inv as ComponentInventoryBase;
				if (comInv != null)
                {
					int slotIndex = r.GetInt();
					int value = r.GetInt();
					int count = r.GetInt();
					byte generation = r.GetByte();
					if (p.FromClient.ID == CommonLib.Net.Server.ID)
                    {
						comInv.NetChangeSlot(slotIndex, value, count, generation, true);
                    }
					else if (CommonLib.MType == CommonLib.MType_Server && p.Flag == PackageFlag.ChangeInventorySlotRequest)
                    {
						var flag = comInv.NetChangeSlot(slotIndex, value, count, generation, false);
						var reply = CommonLib.Net.MakePackage(PackageFlag.ChangeInventorySlot, w => comInv.WriteSlotState(w, slotIndex));
						if (flag)
                        {
							foreach (var c in CommonLib.Net.Peers)
                            {
								if (c.ID == p.FromClientID || c.state == Client.State.Playing) continue;
								CommonLib.Net.SendPackage(reply, c);
                            }
                        }
						else
                        {
							CommonLib.Net.SendPackage(reply, p.FromClient);
                        }
                    }
                }
            }
        }

		public virtual void AddSlotItems(int slotIndex, int value, int count)
		{
			//if (CommonLib.MType == CommonLib.MType_Server) {
			//	Package package = CommonLib.Net.MakePackage(PackageFlag.AddSlotItemsReply, w =>
			//	{
			//		w.Put(Id);
			//		w.Put(slotIndex);
			//		w.Put(value);
			//		w.Put(count);
			//	});
			//	CommonLib.Net.SendPackage(package);
			//}
			AddNetSlotItems(slotIndex, value, count);
		}

		public virtual int RemoveSlotItems(int slotIndex, int count)
		{
			//if (CommonLib.MType != CommonLib.MType_Client) {
			//	Package package = CommonLib.Net.MakePackage(PackageFlag.RemoveSlotItemsReply, w => {
			//		w.Put(Id);
			//		w.Put(slotIndex);
			//		w.Put(count);
			//	});
			//	CommonLib.Net.SendPackage(package);
			//	return RemoveNetSlotItems(slotIndex, count);
			//}
			//return 0;
			return RemoveNetSlotItems(slotIndex, count);
		}

		public virtual void AddNetSlotItems(int slotIndex, int value, int count)
		{
			if (count > 0 && slotIndex >= 0 && slotIndex < m_slots.Count)
			{
				Slot slot = m_slots[slotIndex];
				if ((GetSlotCount(slotIndex) != 0 && GetSlotValue(slotIndex) != value) || GetSlotCount(slotIndex) + count > GetSlotCapacity(slotIndex, value))
				{
					Log.Debug($"未能添加物品[{slotIndex}][{value}][{count}][{GetSlotValue(slotIndex)}]");
					return;
				}
				slot.Value = value;
				slot.Count += count;
				if (count > 0) OnSlotChanged(slotIndex);
			}

		}

		public virtual int RemoveNetSlotItems(int slotIndex, int count)
		{
			if (slotIndex >= 0 && slotIndex < m_slots.Count)
			{
				Slot slot = m_slots[slotIndex];
				count = MathUtils.Min(count, GetSlotCount(slotIndex));
				slot.Count -= count;
				if (slot.Count == 0) slot.Value = 0;
				if (count > 0) OnSlotChanged(slotIndex);
				return count;
			}
			return 0;
		}

		public virtual void DropAllItems(Vector3 position)
		{
			for (int i = 0; i < SlotsCount; i++)
			{
				DropNetSlotItems(i, position, m_random.Float(5f, 10f) * Vector3.Normalize(new Vector3(m_random.Float(-1f, 1f), m_random.Float(1f, 2f), m_random.Float(-1f, 1f))));
			}
		}
		public virtual void DropNetAllItems(Vector3 position)
        {
			for (int i = 0; i < SlotsCount; i++)
			{
				DropNetSlotItems(i, position, m_random.Float(5f, 10f) * Vector3.Normalize(new Vector3(m_random.Float(-1f, 1f), m_random.Float(1f, 2f), m_random.Float(-1f, 1f))));
			}

		}
		public virtual void DropSlotItems(int slotIndex, Vector3 position, Vector3 velocity)
		{
			int slotCount = GetSlotCount(slotIndex);
			if (slotCount > 0)
			{
				int slotValue = GetSlotValue(slotIndex);
				int num = RemoveSlotItems(slotIndex, slotCount);
				if (num > 0)
				{
					Project.FindSubsystem<SubsystemPickables>(throwOnError: true).AddPickable(slotValue, num, position, velocity, null);
				}
			}
		}
		public virtual void DropNetSlotItems(int slotIndex, Vector3 position, Vector3 velocity)
		{
			int slotCount = GetSlotCount(slotIndex);
			if (slotCount > 0)
			{
				int slotValue = GetSlotValue(slotIndex);
				int num = RemoveSlotItems(slotIndex, slotCount);
				if (num > 0)
				{
					Project.FindSubsystem<SubsystemPickables>(throwOnError: true).AddPickable(slotValue, num, position, velocity, null);
				}
			}
		}
	}
}
