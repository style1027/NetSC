using Engine;
using Game.NetWork;

namespace Game
{
	public class SubsystemMemoryBankBlockBehavior : SubsystemEditableItemBehavior<MemoryBankData>
	{
		public override int[] HandledBlocks => new int[1]
		{
			186
		};

		public SubsystemMemoryBankBlockBehavior()
			: base(186)
		{
		}

		public override bool OnEditInventoryItem(IInventory inventory, int slotIndex, ComponentPlayer componentPlayer)
		{
			int value = inventory.GetSlotValue(slotIndex);
			int count = inventory.GetSlotCount(slotIndex);
			int id = Terrain.ExtractData(value);
			MemoryBankData memoryBankData = GetItemData(id);
			if (memoryBankData != null)
			{
				memoryBankData = (MemoryBankData)memoryBankData.Copy();
			}
			else
			{
				memoryBankData = new MemoryBankData();
			}
			DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditMemeryDialogB(memoryBankData, delegate ()
			{
				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.SendEditItemRequest(EditableItemType.MemoryBank, true, slotIndex, default, memoryBankData);
				}
				else
				{
					CommonLib.PerformEditItem(Project, EditableItemType.MemoryBank, (slotIndex, inventory), memoryBankData);
				}
			}));
			return true;
		}

		public override bool OnEditBlock(int x, int y, int z, int value, ComponentPlayer componentPlayer)
		{
			MemoryBankData memoryBankData = GetBlockData(new Point3(x, y, z)) ?? new MemoryBankData();
			DialogsManager.ShowDialog(componentPlayer.GuiWidget,new EditMemeryDialogB(memoryBankData, delegate()
			{
				int face = ((MemoryBankBlock)BlocksManager.Blocks[186]).GetFace(value);
				
				if (CommonLib.WorkType == WorkType.Client)
                {
					CommonLib.SendEditItemRequest(EditableItemType.MemoryBank, false, 0, new CellFace(x, y, z, face), memoryBankData);
                }
                else
				{
					CommonLib.PerformEditItem(Project, EditableItemType.MemoryBank, new CellFace(x, y, z, face), memoryBankData);
				}
			}));
			return true;
		}
	}
}
