using Engine;
using Game.NetWork;
using Game.NetWork.Packages;

namespace Game;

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
        memoryBankData = memoryBankData != null ? (MemoryBankData)memoryBankData.Copy() : new MemoryBankData();
        DialogsManager.ShowDialog(componentPlayer.GuiWidget, new EditMemoryBankDialogAPI(memoryBankData, delegate ()
        {
            var p = new EditableBlockPackage(default, true, inventory.Id, slotIndex, memoryBankData);
            CommonLib.Net.QueuePackage(p);
            if (CommonLib.WorkType != WorkType.Client)
            {
                p.Handle(ProjectNet.project, CommonLib.Net, false);
            }
        }));
        return true;
    }

    public override bool OnEditBlock(int x, int y, int z, int value, ComponentPlayer componentPlayer)
    {
        MemoryBankData memoryBankData = GetBlockData(new Point3(x, y, z)) ?? new MemoryBankData();
        DialogsManager.ShowDialog(componentPlayer.GuiWidget,new EditMemoryBankDialogAPI(memoryBankData, delegate()
        {
            int face = ((MemoryBankBlock)BlocksManager.Blocks[186]).GetFace(value);
            var cell = new CellFace(x, y, z, face);
            var p = new EditableBlockPackage(cell, false, default, default, memoryBankData);
            CommonLib.Net.QueuePackage(p);
            if (CommonLib.WorkType != WorkType.Client)
            {
                p.Handle(ProjectNet.project, CommonLib.Net, false);
            }
        }));
        return true;
    }
}
