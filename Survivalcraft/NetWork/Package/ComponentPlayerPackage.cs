using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentPlayerPackage : IPackage
    {
        public enum PlayerAction
        {
            BodyUpdate,
            StartDig,
            EndDig,
            CancelDig,
            StartAim,
            CancelAim,
            EndAim,
            StartInteract,            
        }

        public byte ID => (byte)PacketType.ComponentPlayer;
        public ComponentPlayer m_player;
        public PlayerAction m_type;
        
        public ComponentPlayerPackage()
        {

        }
        public ComponentPlayerPackage(ComponentPlayer player, PlayerAction type)
        {
            m_type = type;
            m_player = player;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_player.PlayerData.Client.ID);
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    writer.Write((byte)m_player.ComponentMiner.Inventory.ActiveSlotIndex);
                    writer.Write(m_player.ComponentBody.Position);
                    writer.Write(m_player.ComponentBody.Velocity);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            byte clientId = reader.ReadByte();
            m_type = (PlayerAction)reader.ReadByte();
            reader.SocketNode.GetClientByID(clientId);
            reader.Project.FindSubsystem<SubsystemPlayers>().FindPlayerByClient(reader.FromClient, out m_player);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    byte ActiveSlotIndex = reader.ReadByte();
                    var Position = reader.ReadVector3();
                    var Velocity = reader.ReadVector3();
                    if (m_player != null && !m_player.PlayerData.IsMainPlayer)
                    {
                        m_player.ComponentMiner.Inventory.ActiveSlotIndex = reader.ReadByte();
                        m_player.ComponentBody.Position = Position;
                        m_player.ComponentBody.Velocity = Velocity;
                    }
                    break;
            }
        }
    }
}
