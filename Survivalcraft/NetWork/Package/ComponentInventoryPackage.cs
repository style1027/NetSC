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
            ClothingSlotChange,
            InventorySlotChange
        }

        public byte ID => (byte)PacketType.SubsystemInventory;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public EventType m_eventType;

        public IInventory m_inventory;
        public int m_slotIndex;
        public int m_slotValue;
        public int m_slotCount;
        public byte m_generation;

        public List<int> m_clothingList = new List<int>(0);
        public byte m_clothingListCount;
        public ClothingSlot m_clothingSlot;

        public ComponentInventoryPackage()
        {
        }
        public ComponentInventoryPackage(IInventory inventory) {
            m_inventory = inventory;
            m_eventType = EventType.ActiveSlotChange;
        }
        public ComponentInventoryPackage(ComponentClothing inventory, ClothingSlot clothingSlot)
        {
            inventory.Generation++;
            m_inventory = inventory;
            m_clothingSlot = clothingSlot;
            m_eventType = EventType.ClothingSlotChange;
            m_clothingList = inventory.GetClothes(clothingSlot).ToList();
            m_clothingListCount = (byte)m_clothingList.Count;
            m_generation = inventory.Generation;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex, int count, int value)
        {
            inventory.Generation++;
            m_inventory = inventory;
            m_slotCount = count;
            m_slotValue = value;
            m_slotIndex = slotIndex;
            m_eventType = EventType.InventorySlotChange;
            m_generation = inventory.Generation;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_inventory.Id);
            writer.WriteEnum(m_eventType);
            writer.Write(m_generation);
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    writer.Write((byte)m_inventory.ActiveSlotIndex);
                    break;
                case EventType.ClothingSlotChange:
                    writer.WriteEnum(m_clothingSlot);
                    writer.Write(m_clothingListCount);
                    for (byte i = 0; i < m_clothingListCount; i++)
                    {
                        writer.Write(m_clothingList[i]);
                    }
                    break;
                case EventType.InventorySlotChange:
                    writer.Write((byte)m_slotIndex);
                    writer.Write(m_slotCount);
                    writer.Write(m_slotValue);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            int m_inventoryId = reader.ReadInt32();
            m_eventType = reader.ReadEnum<EventType>();
            m_generation = reader.ReadByte();
            var subsystemInventories = reader.Project.FindSubsystem<SubsystemInventories>();
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    byte index = reader.ReadByte();
                    subsystemInventories.FindInventoryById(m_inventoryId, (m_inventory) => {
                        m_inventory.ActiveSlotIndex = index;
                    });
                    break;
                case EventType.ClothingSlotChange:
                    m_clothingSlot = reader.ReadEnum<ClothingSlot>();
                    m_clothingListCount = reader.ReadByte();
                    m_clothingList.Clear();
                    for (byte i = 0; i < m_clothingListCount; i++)
                    {
                        m_clothingList.Add(reader.ReadInt32());
                    }
                    subsystemInventories.FindInventoryById(m_inventoryId, (m_inventory) => {
                        var clothing = m_inventory as ComponentClothing;
                        if (m_inventory.Generation++ <= m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            m_inventory.SetSlotValue((int)m_clothingSlot, m_clothingList);
                        }
                        Console.WriteLine(string.Format("[{0}]/[{1}]处理::{2}", m_generation, m_inventory.Generation, m_slotIndex));
                    });
                    break;
                case EventType.InventorySlotChange:
                    m_slotIndex = reader.ReadByte();
                    m_slotCount = reader.ReadInt32();
                    m_slotValue = reader.ReadInt32();
                    subsystemInventories.FindInventoryById(m_inventoryId, (m_inventory) => {
                        if (m_inventory.Generation++ <= m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            m_inventory.SetSlotValue(m_slotIndex, new ComponentInventoryBase.Slot() { Value = m_slotValue, Count = m_slotCount });
                        }
                        Console.WriteLine(string.Format("[{0}]/[{1}]处理::{2}", m_generation, m_inventory.Generation, m_slotIndex));
                    });
                    break;
            }
        }
    }
}
