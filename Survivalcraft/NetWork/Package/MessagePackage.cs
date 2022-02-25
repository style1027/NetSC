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
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public string m_message;

        public string m_playerName;

        public MessagePackage()
        {
        }
        public MessagePackage(string playerName, string Message)
        {
            m_message = Message;
            m_playerName = playerName;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_message);
            bool flag = m_playerName == null;
            writer.Write(flag);
            if(!flag)writer.Write(m_playerName);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_message = reader.ReadString();
            if (!reader.ReadBoolean())
            {
                m_playerName = reader.ReadString();
            }
            var m_gameWidgets = reader.Project.FindSubsystem<SubsystemGameWidgets>();
            if (reader.IsServer)
            {
                reader.SocketNode.QueuePackage(new MessagePackage(m_playerName, m_message) { Except = reader.FromClient });
            }
            if (m_playerName != null)
            {
                m_gameWidgets.AddNetMessage(string.Format("[{0}]{1}", m_playerName, m_message));
            }
            else
            {
                m_gameWidgets.AddNetMessage(string.Format("[{0}]{1}", "系统", m_message));
            }
        }
    }
}
