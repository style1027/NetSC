using Engine;
using System.Collections.Generic;
using System.Linq;

namespace Game.NetWork.Packages
{
    public class ComponentInventoryPackage : IPackage
    {
        public enum EventType
        {
            ActiveSlotChange,
            InventorySync,
            QueryErrorInventoryInfo,
            FurnaceSync
        }
        public class Slot
        {
            public int slotIndex;
            public byte type;
            public ComponentInventoryBase.Slot SlotItem;
            public List<int> clothingList;
        }

        public byte ID => (byte)PacketType.SubsystemInventory;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public EventType m_eventType;

        public int m_generation;
        public int m_inventory_id;
        public int m_activeSlot;


        public Dictionary<int, List<Slot>> m_slots;
        public Dictionary<IInventory, List<int>> m_syncItems;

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

        public ComponentInventoryPackage(Dictionary<IInventory, List<int>> syncItems)
        {
            m_slots = new Dictionary<int, List<Slot>>();
            m_syncItems = new Dictionary<IInventory, List<int>>();
            SubsystemInventories.Generation++;
            m_eventType = EventType.InventorySync;
            m_generation = SubsystemInventories.Generation;
            foreach (var c in syncItems)
            {
                if (!m_slots.TryGetValue(c.Key.Id, out var slots))
                {
                    slots = new List<Slot>();
                    m_slots.Add(c.Key.Id, slots);
                }
                if (c.Key is ComponentClothing clothing)
                {
                    foreach (var index in c.Value)
                    {
                        Slot slot = new Slot();
                        slot.type = 1;
                        slot.slotIndex = index;
                        slot.clothingList = clothing.GetClothes((ClothingSlot)index).ToList();
                        var tmp = slots.Find(x => x.slotIndex == index );
                        if (tmp == null) slots.Add(slot);
                        else
                        {
                            int p = slots.IndexOf(tmp);
                            slots[p] = slot;
                        }
                    }
                }
                else
                {
                    foreach (var index in c.Value)
                    {
                        Slot slot = new Slot();
                        slot.type = 0;
                        slot.slotIndex = index;
                        slot.SlotItem = new ComponentInventoryBase.Slot() { Count = c.Key.GetSlotCount(index), Value = c.Key.GetSlotValue(index) };
                        var tmp = slots.Find(x => x.slotIndex == index);
                        if (tmp == null) slots.Add(slot);
                        else
                        {
                            int p = slots.IndexOf(tmp);
                            slots[p] = slot;
                        }
                    }
                }
            }
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_eventType);
            writer.Write(m_generation);
            switch (m_eventType)
            {
                case EventType.QueryErrorInventoryInfo:
                    writer.Write(m_inventory_id);
                    break;
                case EventType.ActiveSlotChange:
                    writer.Write(m_inventory_id);
                    writer.Write(m_activeSlot);
                    break;
                case EventType.InventorySync:
                    writer.Write(m_slots.Count);
                    foreach (var item in m_slots)
                    {
                        writer.Write(item.Key);//inventory id
                        writer.Write(item.Value.Count);//list count
                        foreach (var item2 in item.Value)
                        {
                            writer.Write(item2.slotIndex);
                            writer.Write(item2.type);
                            if (item2.type == 0)
                            {
                                writer.Write(item2.SlotItem.Count);
                                writer.Write(item2.SlotItem.Value);
                            }
                            else
                            {
                                writer.Write((byte)item2.clothingList.Count);
                                foreach (var item3 in item2.clothingList)
                                {
                                    writer.Write(item3);
                                }

                            }
                        }
                    }
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_eventType = reader.ReadEnum<EventType>();
            m_generation = reader.ReadInt32();
            switch (m_eventType)
            {
                case EventType.QueryErrorInventoryInfo:
                    m_inventory_id = reader.ReadInt32();
                    break;
                case EventType.ActiveSlotChange:
                    m_inventory_id = reader.ReadInt32();
                    m_activeSlot = reader.ReadInt32();
                    break;
                case EventType.InventorySync:
                    m_slots = new Dictionary<int, List<Slot>>();
                    int count = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        int inventoryId = reader.ReadInt32();
                        int listCount = reader.ReadInt32();
                        List<Slot> slots = new List<Slot>();
                        for (int k = 0; k < listCount; k++)
                        {
                            Slot slot = new Slot();
                            slot.slotIndex = reader.ReadInt32();
                            slot.type = reader.ReadByte();
                            if (slot.type == 0)
                            {
                                slot.SlotItem = new ComponentInventoryBase.Slot() { Count = reader.ReadInt32(), Value = reader.ReadInt32() };
                            }
                            else
                            {
                                slot.clothingList = new List<int>();
                                int listCount2 = reader.ReadByte();
                                for (int j = 0; j < listCount2; j++)
                                {
                                    slot.clothingList.Add(reader.ReadInt32());
                                }
                            }
                            slots.Add(slot);
                        }
                        m_slots.Add(inventoryId, slots);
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
                case EventType.InventorySync:
                    if (SubsystemInventories.Generation + 1 == m_generation || !isServer)
                    {
                        SubsystemInventories.Generation = m_generation;
                        foreach (var item in m_slots)
                        {
#if DEBUG
                            Log.Information($"[{m_eventType}]处理箱子同步generate:[{SubsystemInventories.Generation}] id:[{item.Key}] count:[{item.Value.Count}]");
#endif
                            subsystemInventories.FindInventoryById(item.Key, (inventory) => {
                                foreach (var item2 in item.Value)
                                {
                                    if (item2.type == 0)
                                    {
                                        inventory.SetSlotValue(item2.slotIndex, item2.SlotItem);
                                    }
                                    else
                                    {
                                        inventory.SetSlotValue(item2.slotIndex, item2.clothingList);
                                    }
                                }
                            });
                        }
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    }
                    else
                    {
                        if (isServer)
                        {
                            Except = From;
                            //服务器接收到了客户端不同步的Inventory，服务器下发最新的Inventory
#if DEBUG
                            Log.Information($"强制同步客户端[{From.ID}]的Inventory");
#endif
                            //发送新包会导致+1，所以提前减去1
                            SubsystemInventories.Generation--;
                            m_syncItems = new Dictionary<IInventory, List<int>>();
                            foreach (var item in m_slots)
                            {
                                List<int> vs = new List<int>();
                                subsystemInventories.FindInventoryById(item.Key, (inventory) => {
                                    foreach (var item2 in item.Value)
                                    {
                                        vs.Add(item2.slotIndex);
                                    }
                                    m_syncItems.Add(inventory, vs);
                                });
                            }
                            netNode.QueuePackage(new ComponentInventoryPackage(m_syncItems) { To = From });
                        }
                    }

                    subsystemInventories.FindInventoryById(m_inventory_id, (m_inventory) => {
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
            }
        }
    }
}
