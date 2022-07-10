using Engine;
using System.Collections.Generic;
using System.Linq;

namespace Game.NetWork.Packages
{
    public class ComponentInventoryPackage : IPackage
    {
        public struct Slot
        {
            public byte index;
            public byte count;
            public int value;
        }
        public enum EventType
        {
            ActiveSlotChange,
            ClothingSlotChange,
            InventorySync,
            QueryErrorInventoryInfo
        }

        public byte ID => (byte)PacketType.SubsystemInventory;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public EventType m_eventType;

        public byte m_generation;
        public int m_inventory_id;
        public int m_activeSlot;
        public bool m_forceUpdate;
        public List<Slot> Slots = new List<Slot>();

        public List<int> m_clothingList = new List<int>(0);
        public byte m_clothingListCount;
        public ClothingSlot m_clothingSlot;

        public ComponentInventoryPackage()
        {
        }
        public ComponentInventoryPackage(IInventory inventory, int activeSlot)
        {
            m_inventory_id = inventory.Id;
            m_activeSlot = activeSlot;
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

        public ComponentInventoryPackage(IInventory inventory, bool forceUpdate = false)
        {
            inventory.Generation++;
            m_inventory_id = inventory.Id;
            m_eventType = EventType.InventorySync;
            m_generation = inventory.Generation;
            m_forceUpdate = false;
            for (int i = 0; i < inventory.SlotsCount; i++)
            {
                Slots.Add(new Slot() { index = (byte)i, value = inventory.GetSlotValue(i), count = (byte)inventory.GetSlotCount(i) });
            }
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
                case EventType.InventorySync:
                    writer.Write((byte)Slots.Count);
                    for (int i = 0; i < Slots.Count; i++)
                    {
                        writer.Write(Slots[i].index);
                        writer.Write(Slots[i].count);
                        writer.Write(Slots[i].value);
                    }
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
                case EventType.InventorySync:
                    byte count = reader.ReadByte();
                    for (int i = 0; i < count; i++)
                    {
                        Slots.Add(new Slot() { index = reader.ReadByte(), count = reader.ReadByte(), value = reader.ReadInt32() });
                    }
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemInventories = projectNet.FindSubsystem<SubsystemInventories>();
#if DEBUG
            Log.Information($"[{m_eventType}]处理箱子同步事件[{m_inventory_id}]");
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
                        if (m_inventory.Generation + 1 == m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            m_inventory.SetSlotValue((int)m_clothingSlot, m_clothingList);
                        }
                        if (isServer)
                        {
                            //服务器接收到了客户端不同步的Inventory，服务器下发最新的Inventory
#if DEBUG
                            Log.Information($"强制同步客户端[{From.ID}]的Inventory");
                            netNode.QueuePackage(new ComponentInventoryPackage(clothing, m_clothingSlot) { To = From });
#endif
                        }
                        else
                        {
                            //客户端接受服务器下发的Generation
                            m_inventory.Generation = m_generation;
                            for (int i = 0; i < Slots.Count; i++)
                            {
                                ComponentInventoryBase.Slot slot = new ComponentInventoryBase.Slot();
                                slot.Count = Slots[i].count;
                                slot.Value = Slots[i].value;
                                m_inventory.SetSlotValue(Slots[i].index, slot);
                            }
                        }
                    });

                    if (isServer)
                    {
                        Except = From;
                        netNode.QueuePackage(this);
                    }
                    break;
                case EventType.InventorySync:
                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
                        if (m_inventory.Generation + 1 == m_generation)
                        {
                            m_inventory.Generation = m_generation;
                            for (int i = 0; i < Slots.Count; i++)
                            {
                                ComponentInventoryBase.Slot slot = new ComponentInventoryBase.Slot();
                                slot.Count = Slots[i].count;
                                slot.Value = Slots[i].value;
                                m_inventory.SetSlotValue(Slots[i].index, slot);
                            }
                        }
                        else
                        {
                            if (isServer)
                            {
                                //服务器接收到了客户端不同步的Inventory，服务器下发最新的Inventory
#if DEBUG
                                Log.Information($"强制同步客户端[{From.ID}]的Inventory");
                                netNode.QueuePackage(new ComponentInventoryPackage(m_inventory) { To = From });
#endif
                            }
                            else
                            {
                                //客户端接受服务器下发的Generation
                                m_inventory.Generation = m_generation;
                                for (int i = 0; i < Slots.Count; i++)
                                {
                                    ComponentInventoryBase.Slot slot = new ComponentInventoryBase.Slot();
                                    slot.Count = Slots[i].count;
                                    slot.Value = Slots[i].value;
                                    m_inventory.SetSlotValue(Slots[i].index, slot);
                                }
                            }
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
                            Log.Information($"请求错误的箱子ID[{m_inventory_id}]来自[{m_inventory.GetType().Name}][{extra}]");
                        });
                    }
                    break;
            }
        }
    }
}
