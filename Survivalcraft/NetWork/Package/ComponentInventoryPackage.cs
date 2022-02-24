using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentInventoryPackage : IPackage
    {
        public enum EventType
        {
            ActiveSlotChange,
            AddSlot,
            RemoveSlot,
            DropAll
        }
        public byte ID => (byte)PacketType.SubsystemInventory;
        public Client To { get; set; }
        public Client Except { get; set; }

        public EventType m_eventType;

        public IInventory m_inventory;

        public ComponentInventoryPackage()
        {
        }
        public ComponentInventoryPackage(IInventory inventory, EventType eventType)
        {
            m_inventory = inventory;
            m_eventType = eventType;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_inventory.Id);
            writer.WriteEnum<EventType>(m_eventType);
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    writer.Write((byte)m_inventory.ActiveSlotIndex);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            int m_inventoryId = reader.ReadInt32();
            m_eventType = reader.ReadEnum<EventType>();
            var subsystemInventories = reader.Project.FindSubsystem<SubsystemInventories>();
            subsystemInventories.FindInventoryById(m_inventoryId,out m_inventory);
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    byte index = reader.ReadByte();
                    m_inventory.ActiveSlotIndex = index;
                    break;
            }

        }
    }
}
