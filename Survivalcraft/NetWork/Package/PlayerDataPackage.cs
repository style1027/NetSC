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
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public float m_visibility;
        public TemplatesDatabase.ValuesDictionary m_vd;
        public Guid m_playerGuid;
        public string m_playerName;
        public string m_skinName;
        public PlayerClass m_playerClass;
        public DataType m_type;

        public PlayerDataPackage()
        {

        }
        public PlayerDataPackage(PlayerData playerData,DataType dataType)
        {
            m_vd = new TemplatesDatabase.ValuesDictionary();
            m_type = dataType;
            m_playerName = playerData.Name;
            m_skinName = playerData.CharacterSkinName;
            m_playerGuid = playerData.PlayerGUID;
            m_playerClass = playerData.m_playerClass;
            playerData.Save(m_vd);

        }
        public PlayerDataPackage(PlayerData playerData, float visibility)
        {
            m_vd = new TemplatesDatabase.ValuesDictionary();
            m_type = DataType.VisibilityChange;
            m_visibility = visibility;
            playerData.Save(m_vd);
            m_playerGuid = playerData.PlayerGUID;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            switch (m_type)
            {
                case DataType.AddPlayer:
                case DataType.Create:
                    writer.Write(m_vd);
                    break;
                case DataType.Modify:
                    writer.Write(m_playerGuid);
                    writer.Write(m_playerName);
                    writer.Write(m_skinName);
                    writer.WriteEnum(m_playerClass);
                    break;
                case DataType.ClientKnownPlayer:
                    writer.Write(m_playerGuid);
                    break;
                case DataType.VisibilityChange:
                    writer.Write(m_playerGuid);
                    writer.Write(m_visibility);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<DataType>();
            switch (m_type)
            {
                case DataType.Create:
                    m_vd = reader.ReadValuesDictionary();
                    break;
                case DataType.Modify:
                    m_playerGuid = reader.ReadGuid();
                    m_playerName = reader.ReadString();
                    m_skinName = reader.ReadString();
                    m_playerClass = reader.ReadEnum<PlayerClass>();
                    break;
                case DataType.ClientKnownPlayer:
                    m_playerGuid = reader.ReadGuid();
                    break;
                case DataType.AddPlayer:
                    //客户端接收到添加玩家广播
                    m_vd = reader.ReadPlayerData();
                    break;
                case DataType.VisibilityChange:
                    m_playerGuid = reader.ReadGuid();
                    m_visibility = reader.ReadSingle();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemPlayers = projectNet.FindSubsystem<SubsystemPlayers>();
            switch (m_type)
            {
                case DataType.Create:
                    var playerData = new PlayerData(projectNet);
                    playerData.Load(m_vd);
                    subsystemPlayers.AddPlayerData(playerData);
                    //服务器广播给所有客户端，添加玩家
                    netNode.QueuePackage(new PlayerDataPackage(playerData, DataType.AddPlayer));
                    break;
                case DataType.Modify:
                    var playerData2 = subsystemPlayers.FindPlayerData(p => { return p.PlayerGUID == m_playerGuid; });
                    if (playerData2 != null)
                    {
                        playerData2.Name = m_playerName;
                        playerData2.CharacterSkinName = m_skinName;
                        playerData2.m_playerClass = m_playerClass;
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    }
                    break;
                case DataType.Delete:
                    netNode.RemoveClient(From);
                    break;
                case DataType.ClientKnownPlayer:
                    From.UpdateKnowsPlayer(m_playerGuid);
                    break;
                case DataType.AddPlayer:
                    //客户端接收到添加玩家广播
                    playerData = new PlayerData(projectNet);
                    playerData.Load(m_vd);
                    playerData.VisibiliyRange = SettingsManager.VisibilityRange;
                    subsystemPlayers.AddPlayerData(playerData);
                    netNode.QueuePackage(new PlayerDataPackage(playerData, DataType.ClientKnownPlayer));
                    break;
                case DataType.VisibilityChange:
                    playerData = subsystemPlayers.m_playersData.Find(p => p.PlayerGUID == m_playerGuid);
                    if (playerData != null)
                    {
#if DEBUG
                        Console.WriteLine($"[{playerData.PlayerIndex}]接收到视野范围改变请求[{m_visibility}]");
#endif
                        playerData.VisibiliyRange = m_visibility;
                    }
                    break;
            }
        }
    }
}
