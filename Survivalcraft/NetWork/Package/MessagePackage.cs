using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class MessagePackage : IPackage
    {

        public byte ID => (byte)PacketType.Message;

        public string m_message;

        public byte? m_fromClientId;

        public MessagePackage()
        {
        }
        public MessagePackage( byte? fromClientId, string Message)
        {
            m_message = Message;
            m_fromClientId = fromClientId;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_message);
            writer.Write(m_fromClientId.HasValue);
            if(m_fromClientId.HasValue) writer.Write(m_fromClientId.HasValue);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_message = reader.ReadString();
            if (reader.ReadBoolean())
            {
                m_fromClientId = reader.ReadByte();
            }
            var m_gameWidgets = reader.Project.FindSubsystem<SubsystemGameWidgets>();
            if (m_fromClientId.HasValue && m_fromClientId.Value != m_gameWidgets.MainPlayerData.ClientId)
            {
                m_gameWidgets.AddNetMessage(m_message);
            }
            else
            {
                m_gameWidgets.AddNetMessage(m_message);
            }
        }
    }
}
