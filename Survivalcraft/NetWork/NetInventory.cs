using System;
using System.Collections.Generic;
using Engine;
using GameEntitySystem;
namespace Game
{
	//用于物品展示缓存，暂时先放着
    public class NetInventory:IInventory
    {
        public List<ComponentInventoryBase.Slot> Slots = new List<ComponentInventoryBase.Slot>();

		public Project Project
		{
			get;
		}

		public int SlotsCount
		{
			get;
		}

		public int Id
		{
			get;
		}

		public int VisibleSlotsCount
		{
			get;
			set;
		}

		public int ActiveSlotIndex
		{
			get;
			set;
		}

		public byte Generation
		{
			get;
			set;
		}

		public NetInventory(int SlotCount=1) {
        
        }

		public bool NetChangeSlot(int index, LiteNetLib.Utils.NetDataReader r, bool force) {
			return false;
		}

		public void WriteSlotState(LiteNetLib.Utils.NetDataWriter w, int index) { }

		public int GetSlotValue(int slotIndex) {
			return Slots[slotIndex].Value;
		}

		public int GetSlotCount(int slotIndex) {
			return Slots[slotIndex].Count;
		}

		public int GetSlotCapacity(int slotIndex, int value) {
			return 0;
		}

		public int GetSlotProcessCapacity(int slotIndex, int value) {
			return 0;
		}

		public void AddSlotItems(int slotIndex, int value, int count) { 
		
		}
		public bool AddNetSlotItems(int slotIndex, int value, int count) {
			return false;
		}
		public void ProcessSlotItems(int slotIndex, int value, int count, int processCount, out int processedValue, out int processedCount) {
			processedCount = 0;
			processedValue = 0;
		}

		public int RemoveSlotItems(int slotIndex, int count) {
			return 0;
		}
		public int RemoveNetSlotItems(int slotIndex, int count) {
			return 0;

		}

		public void DropAllItems(Vector3 position) { 
		
		}
		public void DropSlotItems(int slotIndex, Vector3 position, Vector3 velocity) { 
		
		}

		public void DropNetSlotItems(int slotIndex, Vector3 position, Vector3 velocity) { 
		
		}
		public void ProcessNetSlotItems(int slotIndex, int value, int count, int processCount) { 
		
		}
		public void DropNetAllItems(Vector3 position) { 
		
		}


	}
}
