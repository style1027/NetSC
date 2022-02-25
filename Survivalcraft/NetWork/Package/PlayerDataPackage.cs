using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Engine;


namespace Game.NetWork.Packages
{
    public class PlayerDataPackage : IPackage
    {
        public enum DataType
        {
            Create,
            Modify,
            Delete,
            ClientKnownPlayer,
            AddPlayer
        }
        public byte ID => (byte)PacketType.PlayerData;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public PlayerData m_playerData;

        public DataType m_type;

        public PlayerDataPackage()
        {

        }
        public PlayerDataPackage(PlayerData playerData,DataType dataType)
        {
            m_playerData = playerData;
            m_type = dataType;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum<DataType>(m_type);
            switch (m_type)
            {
                case DataType.AddPlayer:
                case DataType.Create:
                    writer.Write(m_playerData);
                    break;
                case DataType.Modify:
                    writer.Write(m_playerData.Name);
                    writer.Write(m_playerData.CharacterSkinName);
                    writer.WriteEnum<PlayerClass>(m_playerData.PlayerClass);
                    break;
                case DataType.Delete:
                    break;
                case DataType.ClientKnownPlayer:
                    writer.Write(m_playerData.PlayerGUID.ToByteArray());
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<DataType>();
            var subsystemPlayers = reader.Project.FindSubsystem<SubsystemPlayers>();
            switch (m_type)
            {
                case DataType.Create:
                    m_playerData = reader.ReadPlayerData();
                    subsystemPlayers.AddPlayerData(m_playerData);
                    //服务器广播给所有客户端，添加玩家
                    reader.SocketNode.QueuePackage(new PlayerDataPackage(m_playerData, DataType.AddPlayer));
                    break;
                case DataType.Modify:
                    string name = reader.ReadString();
                    string skinName = reader.ReadString();
                    PlayerClass playerClass = reader.ReadEnum<PlayerClass>();
                    subsystemPlayers.FindPlayerByClient(reader.FromClient,out var player);
                    break;
                case DataType.Delete:
                    reader.SocketNode.RemoveClient(reader.FromClient);
                    break;
                case DataType.ClientKnownPlayer:
                    var data = reader.ReadBytes(16);
                    Guid guid = new Guid(data);
                    reader.FromClient.KnowsPlayer(guid);
                    break;
                case DataType.AddPlayer:
                    //客户端接收到添加玩家广播
                    m_playerData = reader.ReadPlayerData();
                    subsystemPlayers.AddPlayerData(m_playerData);
                    reader.SocketNode.QueuePackage(new PlayerDataPackage(m_playerData,DataType.ClientKnownPlayer));
                    break;
            }
        }
    }
}
