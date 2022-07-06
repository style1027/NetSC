using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.NetWork.Packages
{
    public class ComponentInventoryPackage : IPackage
    {
        public enum EventType
        {
            ActiveSlotChange,
            ClothingSlotChange,
            InventorySlotChange,
            QueryErrorInventoryInfo
        }

        public byte ID => (byte)PacketType.SubsystemInventory;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public EventType m_eventType;

        public int m_slotIndex;
        public int m_slotValue;
        public int m_slotCount;
        public byte m_generation;
        public int m_inventory_id;
        public int m_activeSlot;

        public List<int> m_clothingList = new List<int>(0);
        public byte m_clothingListCount;
        public ClothingSlot m_clothingSlot;

        public ComponentInventoryPackage()
        {
        }
        public ComponentInventoryPackage(IInventory inventory) {
            m_inventory_id = inventory.Id;
            m_activeSlot = inventory.ActiveSlotIndex;
            m_eventType = EventType.ActiveSlotChange;
        }
        public ComponentInventoryPackage(int inventory_id, EventType eventType)
        {
            m_inventory_id = inventory_id;
            m_eventType = eventType;
        }
        public ComponentInventoryPackage(ComponentClothing inventory, ClothingSlot clothingSlot)
        {
            inventory.Generation++;
            m_inventory_id = inventory.Id;
            m_clothingSlot = clothingSlot;
            m_eventType = EventType.ClothingSlotChange;
            m_clothingList = inventory.GetClothes(clothingSlot).ToList();
            m_clothingListCount = (byte)m_clothingList.Count;
            m_generation = inventory.Generation;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex, int count, int value)
        {
            inventory.Generation++;
            m_inventory_id = inventory.Id;
            m_slotCount = count;
            m_slotValue = value;
            m_slotIndex = slotIndex;
            m_eventType = EventType.InventorySlotChange;
            m_generation = inventory.Generation;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_inventory_id);
            writer.WriteEnum(m_eventType);
            writer.Write(m_generation);
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    writer.Write(m_activeSlot);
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
            m_inventory_id = reader.ReadInt32();
            m_eventType = reader.ReadEnum<EventType>();
            m_generation = reader.ReadByte();
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    m_activeSlot = reader.ReadInt32();
                    break;
                case EventType.ClothingSlotChange:
                    m_clothingSlot = reader.ReadEnum<ClothingSlot>();
                    m_clothingListCount = reader.ReadByte();
                    m_clothingList.Clear();
                    for (byte i = 0; i < m_clothingListCount; i++)
                    {
                        m_clothingList.Add(reader.ReadInt32());
                    }
                    break;
                case EventType.InventorySlotChange:
                    m_slotIndex = reader.ReadByte();
                    m_slotCount = reader.ReadInt32();
                    m_slotValue = reader.ReadInt32();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemInventories = projectNet.FindSubsystem<SubsystemInventories>();
#if DEBUG
            Console.WriteLine($"[{m_eventType}]处理箱子同步事件[{m_inventory_id}]");
#endif
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        m_inventory.ActiveSlotIndex = m_activeSlot;
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case EventType.ClothingSlotChange:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        var clothing = m_inventory as ComponentClothing;
                        if (++m_inventory.Generation <= m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            m_inventory.SetSlotValue((int)m_clothingSlot, m_clothingList);
                        }
                    });
                    if (isServer)
                    {
                        Except = From;
                        netNode.QueuePackage(this);
                    }
                    break;
                case EventType.InventorySlotChange:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        if (++m_inventory.Generation <= m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            m_inventory.SetSlotValue(m_slotIndex, new ComponentInventoryBase.Slot() { Value = m_slotValue, Count = m_slotCount });
                        }
                    });
                    if (isServer)
                    {
                        Except = From;
                        netNode.QueuePackage(this);
                    }
                    break;
                case EventType.QueryErrorInventoryInfo:
                    if (isServer)
                    {
                        subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                            string extra = "";
                            if (m_inventory is ComponentCraftingTable t)
                            {
                                extra = t.Entity.ValuesDictionary.DatabaseObject.Name;
                            }
                            Console.WriteLine($"请求错误的箱子ID[{m_inventory_id}]来自[{m_inventory.GetType().Name}][{extra}]");
                        });
                    }
                    break;
            }
        }
    }
}
