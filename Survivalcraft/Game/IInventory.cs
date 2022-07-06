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

		int VisibleSlotsCount { get; set; }

		int ActiveSlotIndex { get; set; }

		byte Generation { get; set; }

		void OnSlotChanged(int slotIndex);

		void SetSlotValue(int slotIndex, object obj);

		int GetSlotValue(int slotIndex);

		int GetSlotCount(int slotIndex);

		/// <summary>
		/// 获取某个物品的容量
		/// </summary>
		/// <param name="slotIndex"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		int GetSlotCapacity(int slotIndex, int value);

		/// <summary>
		/// 获取当某个物品拖向另一个物品的容量
		/// </summary>
		/// <param name="slotIndex"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		int GetSlotProcessCapacity(int slotIndex, int value);

		void AddSlotItems(int slotIndex, int value, int count);

		bool AddNetSlotItems(int slotIndex, int value, int count);
		/// <summary>
		/// 当某个物品拖向另一个物品时执行
		/// </summary>
		/// <param name="slotIndex">目标物品的位置</param>
		/// <param name="value">来自物品的value</param>
		/// <param name="count">来自物品的总数量</param>
		/// <param name="processCount">来自物品的可用数量</param>
		/// <param name="processedValue">操作后来自物品的value</param>
		/// <param name="processedCount">操作后来自物品的剩余数量</param>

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
