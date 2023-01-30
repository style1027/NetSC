#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdItem : AbstractProcessCmd
    {
        public override string Cmd => "item";

        public override string Introduce => "/item (物品id) (数量)    -获取物品";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;

        public override void ProcessCmd()
        {
            if (m_isTerminal == true)
            {
                SendMessage("item", "控制台不能使用哦");
                return;
            }

            if (m_messageDatas.Length == 3)
            {
                if (int.TryParse(m_messageDatas[1], out int valueID) == true && int.TryParse(m_messageDatas[2], out int count) == true)
                {
                    var inventory = m_client.PlayerData.ComponentPlayer.Entity.FindComponent<ComponentInventory>();
                    for (int index = 0; index < inventory.SlotsCount; index++)
                    {
                        int slotValue = inventory.GetSlotValue(index);
                        int slotCount = inventory.GetSlotCount(index);
                        int slotCapacity = inventory.GetSlotCapacity(index, valueID);
                        if ((slotCount != 0 && slotValue != valueID) || slotCount + count > slotCapacity)
                        {
                            continue;
                        }
                        inventory.AddSlotItems(index, valueID, count);
                        SendMessage("item", "物品已经送达，请注意你的背包");
                        return;
                    }
                    SendMessage("item", "你的背包已经满了");


                }
            }


        }
    }
}

#endif