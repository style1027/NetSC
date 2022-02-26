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
            AddPlayer,
            VisibilityChange
        }
        public byte ID => (byte)PacketType.PlayerData;
        public Client To { get; set; }
        public Client Except { get; set; }
        public float m_visibility;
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
        public PlayerDataPackage(PlayerData playerData, float visibility)
        {
            m_playerData = playerData;
            m_type = DataType.VisibilityChange;
            m_visibility = m_playerData.VisibiliyRange;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            switch (m_type)
            {
                case DataType.AddPlayer:
                case DataType.Create:
                    writer.Write(m_playerData);
                    break;
                case DataType.Modify:
                    writer.Write(m_playerData.PlayerGUID);
                    writer.Write(m_playerData.Name);
                    writer.Write(m_playerData.CharacterSkinName);
                    writer.WriteEnum(m_playerData.PlayerClass);
                    break;
                case DataType.Delete:
                    break;
                case DataType.ClientKnownPlayer:
                    writer.Write(m_playerData.PlayerGUID.ToByteArray());
                    break;
                case DataType.VisibilityChange:
                    writer.Write(m_playerData.PlayerGUID);
                    writer.Write(m_visibility);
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
                    Guid guid1 = reader.ReadGuid();
                    string name = reader.ReadString();
                    string skinName = reader.ReadString();
                    PlayerClass playerClass = reader.ReadEnum<PlayerClass>();
                    var playerData2 = subsystemPlayers.FindPlayerData(p => { return p.PlayerGUID == guid1; });
                    if (playerData2 != null)
                    {
                        playerData2.Name = name;
                        playerData2.CharacterSkinName = skinName;
                        if (reader.IsServer)
                        {
                            reader.SocketNode.QueuePackage(new PlayerDataPackage(playerData2, DataType.Modify) { Except = reader.FromClient });
                        }
                    }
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
                case DataType.VisibilityChange:
                    guid = reader.ReadGuid();
                    m_visibility = reader.ReadSingle();
                    var playerData = subsystemPlayers.m_playersData.Find(p => p.PlayerGUID == guid);
                    if (playerData != null)
                    {
                        playerData.VisibiliyRange = m_visibility;
                    }
                    break;
            }
        }
    }
}
