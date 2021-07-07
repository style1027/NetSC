using Engine;
using GameEntitySystem;

namespace Game
{
	public interface IInventory
	{
		Project Project
		{
			get;
		}

		int SlotsCount
		{
			get;
		}

		int Id
		{
			get;
		}

		int VisibleSlotsCount
		{
			get;
			set;
		}

		int ActiveSlotIndex
		{
			get;
			set;
		}

		byte Generation
        {
			get;
			set;
        }

		bool NetChangeSlot(int index, LiteNetLib.Utils.NetDataReader r, bool force);
		void WriteSlotState(LiteNetLib.Utils.NetDataWriter w, int index);

		int GetSlotValue(int slotIndex);

		int GetSlotCount(int slotIndex);

		int GetSlotCapacity(int slotIndex, int value);

		int GetSlotProcessCapacity(int slotIndex, int value);

		void AddSlotItems(int slotIndex, int value, int count);

		bool AddNetSlotItems(int slotIndex, int value, int count);
		void ProcessSlotItems(int slotIndex, int value, int count, int processCount, out int processedValue, out int processedCount);

		int RemoveSlotItems(int slotIndex, int count);
		int RemoveNetSlotItems(int slotIndex, int count);

		void DropAllItems(Vector3 position);
		void DropSlotItems(int slotIndex, Vector3 position, Vector3 velocity);

		void DropNetSlotItems(int slotIndex, Vector3 position, Vector3 velocity);
		void ProcessNetSlotItems(int slotIndex, int value, int count, int processCount);
		void DropNetAllItems(Vector3 position);
	}
}
