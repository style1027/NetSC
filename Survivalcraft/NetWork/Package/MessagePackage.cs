namespace Game.NetWork.Packages
{
    public class MessagePackage : IPackage
    {

        public byte ID => (byte)PacketType.Message;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public string m_message;
        public string m_playerName;
        public byte m_messageType = 0;
        public System.Collections.Generic.List<byte> m_toClients = new System.Collections.Generic.List<byte>();
        public MessagePackage()
        {
        }
        public MessagePackage(string playerName, string Message, byte type, System.Collections.Generic.List<byte> toClients)
        {
            m_message = Message;
            m_playerName = playerName;
            m_messageType = type;
            if (toClients != null) m_toClients.AddRange(toClients);
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_messageType);
            writer.Write((byte)m_toClients.Count);
            for (byte i = 0; i < m_toClients.Count; i++)
            {
                writer.Write(m_toClients[i]);
            }
            writer.Write(m_message);
            if (m_playerName == null) writer.Write(false);
            else
            {
                writer.Write(true);
                writer.Write(m_playerName);
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_messageType = reader.ReadByte();
            byte count = reader.ReadByte();
            for (int i = 0; i < count; i++) { m_toClients.Add(reader.ReadByte()); }
            m_message = reader.ReadString();
            if (reader.ReadBoolean())
            {
                m_playerName = reader.ReadString();
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var m_gameWidgets = projectNet.FindSubsystem<SubsystemGameWidgets>();
            m_gameWidgets.AddNetMessage(m_message, m_playerName, m_messageType, m_toClients);
            if (isServer)
            {
#if NOGUI

                if(Game.Server.CmdManager.HandleMessage(m_playerName, netNode,From,m_message) == true)
                {
                    return;
                }
#endif

                bool flag = projectNet.FindSubsystem<SubsystemPlayers>().NoMsgPlayerGuidList.Contains(From.GUID.ToString());
                if (!flag)
                {
                    Except = From;
                    netNode.QueuePackage(this);
                }
            }
        }
    }
}
