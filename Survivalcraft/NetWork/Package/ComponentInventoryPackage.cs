using Engine;
using System.Collections.Generic;

namespace Game.NetWork.Packages
{
    public class ComponentInventoryPackage : IPackage
    {
        public enum EventType
        {
            ActiveSlotChange,
            QueryErrorInventoryInfo,
            FurnaceSync,
            RequestAddSlotItems,
            RequestRemoveSlotItems,
            SetSlotData
        }

        public byte ID => (byte)PacketType.SubsystemInventory;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public EventType m_eventType;

        public int m_inventory_id;
        public int m_activeSlot;
        public int m_slotValue;
        public int m_slotCount;
        public byte m_slotType;
        public List<int> m_clothingList = new List<int>();



        public ComponentInventoryPackage()
        {

        }

        public ComponentInventoryPackage(int inventory_id, int activeSlot)
        {
            m_inventory_id = inventory_id;
            m_activeSlot = activeSlot;
            m_eventType = EventType.ActiveSlotChange;
        }

        public ComponentInventoryPackage(int inventory_id)
        {
            m_inventory_id = inventory_id;
            m_eventType = EventType.QueryErrorInventoryInfo;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex, int slotCount, int slotValue)
        {
            m_eventType = EventType.RequestAddSlotItems;
            m_inventory_id = inventory.Id;
            m_activeSlot = slotIndex;
            m_slotCount = slotCount;
            m_slotValue = slotValue;
            m_slotType = 0;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex, IEnumerable<int> clothingList)
        {
            m_eventType = EventType.RequestAddSlotItems;
            m_inventory_id = inventory.Id;
            m_activeSlot = slotIndex;
            m_clothingList.AddRange(clothingList);
            m_slotType = 1;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex, int slotCount)
        {
            m_inventory_id = inventory.Id;
            m_eventType = EventType.RequestRemoveSlotItems;
            m_activeSlot = slotIndex;
            m_slotCount = slotCount;
        }

        public ComponentInventoryPackage(IInventory inventory, int slotIndex)
        {
            m_inventory_id = inventory.Id;
            m_eventType = EventType.SetSlotData;
            if (inventory is ComponentInventoryBase || inventory is ComponentCreativeInventory) m_slotType = 0;
            else if (inventory is ComponentClothing) m_slotType = 1;
            else m_slotType = 2;
            m_activeSlot = slotIndex;
            switch (m_slotType)
            {
                case 0:
                    m_slotCount = inventory.GetSlotCount(slotIndex);
                    m_slotValue = inventory.GetSlotValue(slotIndex);
                    break;
                case 1:
                    var cc = inventory as ComponentClothing;
                    m_clothingList.AddRange(cc.GetClothes((ClothingSlot)m_activeSlot));
                    break;
            }
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_eventType);
            writer.Write(m_inventory_id);
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    writer.Write(m_activeSlot);
                    break;
                case EventType.RequestAddSlotItems:
                    writer.Write(m_slotType);
                    writer.Write(m_activeSlot);
                    switch (m_slotType)
                    {
                        case 0:
                            writer.Write(m_slotCount);
                            writer.Write(m_slotValue);
                            break;
                        case 1:
                            writer.Write((byte)m_clothingList.Count);
                            foreach (int v in m_clothingList)
                            {
                                writer.Write(v);
                            }
                            break;
                    }
                    break;
                case EventType.RequestRemoveSlotItems:
                    writer.Write(m_activeSlot);
                    writer.Write(m_slotCount);
                    break;
                case EventType.SetSlotData:
                    writer.Write(m_activeSlot);
                    writer.Write(m_slotType);
                    switch (m_slotType)
                    {
                        case 0:
                            writer.Write(m_slotCount);
                            writer.Write(m_slotValue);
                            break;
                        case 1:
                            writer.Write((byte)m_clothingList.Count);
                            foreach (int v in m_clothingList)
                            {
                                writer.Write(v);
                            }
                            break;
                    }
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_eventType = reader.ReadEnum<EventType>();
            m_inventory_id = reader.ReadInt32();
            switch (m_eventType)
            {
                case EventType.ActiveSlotChange:
                    m_activeSlot = reader.ReadInt32();
                    break;
                case EventType.RequestAddSlotItems:
                    m_slotType = reader.ReadByte();
                    m_activeSlot = reader.ReadInt32();
                    switch (m_slotType)
                    {
                        case 0:
                            m_slotCount = reader.ReadInt32();
                            m_slotValue = reader.ReadInt32();
                            break;
                        case 1:
                            byte count = reader.ReadByte();
                            for (byte i = 0; i < count; i++)
                            {
                                m_clothingList.Add(reader.ReadInt32());
                            }
                            break;
                    }
                    break;
                case EventType.RequestRemoveSlotItems:
                    m_activeSlot = reader.ReadInt32();
                    m_slotCount = reader.ReadInt32();
                    break;
                case EventType.SetSlotData:
                    m_activeSlot = reader.ReadInt32();
                    m_slotType = reader.ReadByte();
                    switch (m_slotType)
                    {
                        case 0:
                            m_slotCount = reader.ReadInt32();
                            m_slotValue = reader.ReadInt32();
                            break;
                        case 1:
                            byte count = reader.ReadByte();
                            for (byte i = 0; i < count; i++)
                            {
                                m_clothingList.Add(reader.ReadInt32());
                            }
                            break;
                    }
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemInventories = projectNet.FindSubsystem<SubsystemInventories>();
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
                case EventType.QueryErrorInventoryInfo:
                    if (isServer)
                    {
                        subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                            string extra = "";
                            if (m_inventory is ComponentCraftingTable t)
                            {
                                extra = t.Entity.ValuesDictionary.DatabaseObject.Name;
                            }
                            Log.Information($"请求错误的箱子ID[{m_inventory_id}]来自[{m_inventory.GetType().Name}][{extra}]");
                        });
                    }
                    break;
                case EventType.RequestAddSlotItems:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        switch (m_slotType)
                        {
                            case 0:
                                m_inventory.AddSlotItems(m_activeSlot, m_slotValue, m_slotCount);
                                break;
                            case 1:
                                (m_inventory as ComponentClothing).SetClothes((ClothingSlot)m_activeSlot, m_clothingList);
                                break;
                        }
                    });
                    break;
                case EventType.RequestRemoveSlotItems:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        m_inventory.RemoveSlotItems(m_activeSlot, m_slotCount);
                    });
                    break;
                case EventType.SetSlotData:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        switch (m_slotType)
                        {
                            case 0:
                                m_inventory.SetSlotValue(m_activeSlot, new ComponentInventoryBase.Slot() { Count = m_slotCount, Value = m_slotValue });
                                break;
                            case 1:
                                m_inventory.SetSlotValue(m_activeSlot, m_clothingList);
                                break;
                        }
                    });
                    break;
            }
        }
    }
}
