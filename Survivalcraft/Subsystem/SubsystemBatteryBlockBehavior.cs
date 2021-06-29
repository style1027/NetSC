using Game.NetWork;

namespace Game
{
	public class SubsystemBatteryBlockBehavior : SubsystemBlockBehavior
	{
		public override int[] HandledBlocks => new int[1]
		{
			138
		};

		public override bool OnEditInventoryItem(IInventory inventory, int slotIndex, ComponentPlayer componentPlayer)
		{
			int value = inventory.GetSlotValue(slotIndex);
			int count = inventory.GetSlotCount(slotIndex);
			int data = Terrain.ExtractData(value);
			int voltageLevel = BatteryBlock.GetVoltageLevel(data);
			DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditBatteryDialog(voltageLevel, delegate(int newVoltageLevel)
			{
				int data2 = BatteryBlock.SetVoltageLevel(data, newVoltageLevel);
				int num = Terrain.ReplaceData(value, data2);
				if (num != value)
				{
					if (CommonLib.WorkType == WorkType.Client)
					{
						CommonLib.SendEditItemRequest(EditableItemType.Battery, true, slotIndex, default, newVoltageLevel);
					}
					else
					{
						CommonLib.PerformEditItem(Project, EditableItemType.Battery, (slotIndex, inventory), newVoltageLevel);
					}
				}
			}));
			return true;
		}

		public override bool OnEditBlock(int x, int y, int z, int value, ComponentPlayer componentPlayer)
		{
			int data = Terrain.ExtractData(value);
			int voltageLevel = BatteryBlock.GetVoltageLevel(data);
			DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditBatteryDialog(voltageLevel, delegate(int newVoltageLevel)
			{
				int num = BatteryBlock.SetVoltageLevel(data, newVoltageLevel);
				if (num != data)
				{
					if (CommonLib.WorkType == WorkType.Client)
					{
						CommonLib.SendEditItemRequest(EditableItemType.Battery, false, 0, new CellFace(x, y, z, 4), newVoltageLevel);
					}
					else
					{
						CommonLib.PerformEditItem(Project, EditableItemType.Battery, new CellFace(x, y, z, 4), newVoltageLevel);
					}
				}
			}));
			return true;
		}
	}
}
