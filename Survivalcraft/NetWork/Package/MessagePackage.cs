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
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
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
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var m_gameWidgets = projectNet.FindSubsystem<SubsystemGameWidgets>();
            if (m_playerName != null)
            {
                m_gameWidgets.AddNetMessage(string.Format("[{0}]{1}", m_playerName, m_message));
            }
            else
            {
                m_gameWidgets.AddNetMessage(string.Format("[{0}]{1}", "系统", m_message));
            }
            if (isServer)
            {
                Except = From;
                netNode.QueuePackage(this);
            }
        }
    }
}
