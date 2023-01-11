using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class InventoryOpenPackage : IPackage
    {
        public byte ID => (byte)PacketType.InventoryOpen;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public enum EventType
        {
            InventoryID,
            Point
        }

        public int m_inventoryId;

        public EventType m_type;

        public Point3 m_point3;

        public InventoryOpenPackage()
        {

        }

        public InventoryOpenPackage(int inventoryId)
        {
            m_inventoryId= inventoryId;
            m_type= EventType.InventoryID;
        }

        public InventoryOpenPackage(IInventory inventory)
        {
            m_inventoryId = inventory.Id;
            m_type= EventType.InventoryID;
        }

        public InventoryOpenPackage(Point3 point3)
        {
            m_point3= point3;
            m_type = EventType.Point;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            switch(m_type)
            {
                case EventType.InventoryID:
                    writer.Write(m_inventoryId);
                    break;
                case EventType.Point:
                    writer.Write(m_point3);
                    break;
            }
        }

        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            switch(m_type)
            {
                case EventType.InventoryID:
                    m_inventoryId = reader.ReadInt32();
                    break;
                case EventType.Point:
                    m_point3 = reader.ReadPoint3();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemInventories = projectNet.FindSubsystem<SubsystemInventories>();
            switch (m_type)
            {
                case EventType.InventoryID:
                    if(isServer)
                    {
                        IInventory inventory = subsystemInventories.GetInventoryById(m_inventoryId);
                        if (inventory != null)
                        {
#if NOGUI
                            if (Game.Server.PlayerEvent.PlayerInventoryOpenEventManager.PlayerOpenInventoryEvent(From.PlayerData, inventory) == false)
                            {
                                return;
                            }
#endif
                            IPackage package = new InventoryOpenPackage(inventory);
                            package.To = From;
                            CommonLib.Net.QueuePackage(package);
                        }
                    }
                    else
                    {
                        IInventory inventory = subsystemInventories.GetInventoryById(m_inventoryId);
                        if(inventory != null)
                        {
                            var player = CommonLib.MainPlayer;
                            // 箱子
                            if (inventory is ComponentChest componentChest)
                            {
                                player.ComponentGui.ModalPanelWidget = new ChestWidget(player.ComponentMiner.Inventory, componentChest);
                                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                            }
                            // 熔炉
                            else if(inventory is ComponentFurnace componentFurnace)
                            {
                                player.ComponentGui.ModalPanelWidget = new FurnaceWidget(player.ComponentMiner.Inventory, componentFurnace);
                                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                            }
                            // 发射器
                            else if(inventory is ComponentDispenser componentDispenser)
                            {
                                player.ComponentMiner.ComponentPlayer.ComponentGui.ModalPanelWidget = new DispenserWidget(player.ComponentMiner.Inventory, componentDispenser);
                                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                            }
                            // 其实后面还得做个工具台，不过暂时先不弄了，东西应该放箱子里面才对
                        }
                    }
                    break;
                 case EventType.Point:
                    if(isServer)
                    {
                        var subsystemBlockEntities = projectNet.FindSubsystem<SubsystemBlockEntities>();
                        ComponentBlockEntity blockEntity = subsystemBlockEntities.GetBlockEntity(m_point3.X, m_point3.Y, m_point3.Z);
                        if (blockEntity != null)
                        {
                            IInventory inventory = blockEntity.Entity.FindComponent<IInventory>(throwOnError: false);
                            if(inventory != null)
                            {
#if NOGUI
                                if(Game.Server.PlayerEvent.PlayerInventoryOpenEventManager.PlayerOpenPointInventoryEvent(From.PlayerData,  m_point3, inventory) == false)
                                {
                                    return;
                                }
#endif
                                IPackage package = new InventoryOpenPackage(inventory);
                                package.To = From;
                                CommonLib.Net.QueuePackage(package);
                            }
                        }
                    }
                    break;
            }
        }
    }
}
