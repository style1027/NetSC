using Engine;
using Game.NetWork;

namespace Game
{
	public class SubsystemTruthTableCircuitBlockBehavior : SubsystemEditableItemBehavior<TruthTableData>
	{
		public override int[] HandledBlocks => new int[1]
		{
			188
		};

		public SubsystemTruthTableCircuitBlockBehavior()
			: base(188)
		{
		}

		public override bool OnEditInventoryItem(IInventory inventory, int slotIndex, ComponentPlayer componentPlayer)
		{
			int value = inventory.GetSlotValue(slotIndex);
			int count = inventory.GetSlotCount(slotIndex);
			int id = Terrain.ExtractData(value);
			TruthTableData truthTableData = GetItemData(id);
			if (truthTableData != null)
			{
				truthTableData = (TruthTableData)truthTableData.Copy();
			}
			else
			{
				truthTableData = new TruthTableData();
			}
			DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditTruthTableDialog(truthTableData, delegate
			{
				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.SendEditItemRequest(EditableItemType.TruthTable, true, slotIndex, default, truthTableData);
				}
				else
				{
					int data = StoreItemDataAtUniqueId(truthTableData);
					int value2 = Terrain.ReplaceData(value, data);
					inventory.RemoveSlotItems(slotIndex, count);
					inventory.AddSlotItems(slotIndex, value2, count);
				}
			}));
			return true;
		}

		public override bool OnEditBlock(int x, int y, int z, int value, ComponentPlayer componentPlayer)
		{
			TruthTableData truthTableData = GetBlockData(new Point3(x, y, z)) ?? new TruthTableData();
			DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditTruthTableDialog(truthTableData, delegate
			{
				int face = ((TruthTableCircuitBlock)BlocksManager.Blocks[188]).GetFace(value);

				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.SendEditItemRequest(EditableItemType.TruthTable, false, 0, new CellFace(x, y, z, face), truthTableData);
				}
				else
				{
					SetBlockData(new Point3(x, y, z), truthTableData);
					SubsystemElectricity subsystemElectricity = base.SubsystemTerrain.Project.FindSubsystem<SubsystemElectricity>(throwOnError: true);
					ElectricElement electricElement = subsystemElectricity.GetElectricElement(x, y, z, face);
					if (electricElement != null)
					{
						subsystemElectricity.QueueElectricElementForSimulation(electricElement, subsystemElectricity.CircuitStep + 1);
					}
				}
			}));
			return true;
		}
	}
}
