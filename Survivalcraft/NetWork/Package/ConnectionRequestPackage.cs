using Engine;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Xml;
using System.IO;
using TemplatesDatabase;

namespace Game.NetWork.Packages
{
    public class ConnectionRequestPackage : IPackage
    {
        public byte ID => (byte)PackageType.ConnectionRequest;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.NotConnected;
        const int verrifyMagic = 9421523;//校验码
        int m_magic;
        string m_version;
        string m_password;
        string m_user;
        string m_token;
        Guid m_tmp_token;
        List<ModEntity> modInfos;

        string nickname = string.Empty;
        string communityAccountId = string.Empty;

        public ConnectionRequestPackage()
        {

        }

        public ConnectionRequestPackage(Guid tmp_token, string serverVersion, string user, string token, string passwd, List<ModEntity> modEntities)
        {
            if (passwd == null) passwd = string.Empty;
            if (serverVersion == null) serverVersion = string.Empty;
            m_magic = verrifyMagic;
            m_tmp_token = tmp_token;
            m_user = user;
            m_token = token;
            m_version = serverVersion;
            m_password = passwd;
            modInfos = new List<ModEntity>();
            modInfos.AddRange(modEntities);
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            StringBuilder ConnectionError = new StringBuilder();
            if (string.IsNullOrEmpty(m_token))
            {
                netNode.SendWriterFromPackage(new ConnectionRejectPackage("身份信息为空，验证失败"), From.Request, true);
                return;
            }
            if (projectNet.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin)
            {
                string token = string.Empty;
                var key = ModsManager.GetMd5(m_user + "/" + m_token);
                var saveKey = "loginCache" + key;
                if (ModsManager.Configs.TryGetValue(saveKey, out var v))
                {
                    bool useExternalPassword = false;
                    var jsonObj = (SimpleJson.JsonObject)SimpleJson.SimpleJson.DeserializeObject(v);
                    SimpleJson.JsonObject dataInfo = (jsonObj["data"] as SimpleJson.JsonObject);
                    nickname = dataInfo["nickname"].ToString();
                    communityAccountId = dataInfo["id"].ToString();
                    token = dataInfo["token"].ToString();
#if NOGUI
                    if (Server.BanEventManager.IsBan(nickname, communityAccountId, m_password, From.Request.RemoteEndPoint.Address.ToString(), netNode, From, out bool UseExternalPassword) == true)
                    {
                        return;
                    }
                    useExternalPassword = UseExternalPassword;
#endif
                    if (string.IsNullOrEmpty(nickname))
                    {
                        nickname = "Anonymous_" + (new Engine.Random()).Int(10000, 99999);
                    }
                    Log.Information($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}[{From.IPPoint}]用户[缓存]登录名称[{nickname}]，社区ID[{communityAccountId}]");
                    AcceptAclient(token, netNode, ConnectionError, useExternalPassword, saveKey);
                }
                else
                {
                    var header = new Dictionary<string, string> { { "Content-Type", "application/x-www-form-urlencoded" } };
                    var postData = WebManager.UrlParametersToStream(new Dictionary<string, string>() { { "user", m_user }, { "token", key }, { "client_ip", From.IPPoint.ToString() }, { "server_ip", CommonLib.GetInnerIp() } });
                    WebManager.Post(SchubExternalContentProvider.GetPath("/com/checkUser_t"), null, header, postData, new CancellableProgress(), data =>
                    {
                        bool useExternalPassword = false;
                        string ret = Encoding.UTF8.GetString(data);
                        var jsonObj = (SimpleJson.JsonObject)SimpleJson.SimpleJson.DeserializeObject(ret);
                        if (jsonObj["code"].ToString() != "200")
                        {
                            ConnectionError.AppendLine("用户校验失败，请重新登录社区");
                        }
                        else
                        {
                            //缓存信息
                            ModsManager.Configs[saveKey] = ret;
                            SimpleJson.JsonObject dataInfo = (jsonObj["data"] as SimpleJson.JsonObject);
                            nickname = dataInfo["nickname"].ToString();
                            communityAccountId = dataInfo["id"].ToString();
                            token = dataInfo["token"].ToString();
                            if (string.IsNullOrEmpty(nickname))
                            {
                                nickname = "Anonymous_" + (new Engine.Random()).Int(10000, 99999);
                            }
                            Log.Information($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}[{From.IPPoint}]用户登录名称[{nickname}]，社区ID[{communityAccountId}]");

#if NOGUI
                            if (Server.BanEventManager.IsBan(nickname, communityAccountId, m_password, From.Request.RemoteEndPoint.Address.ToString(), netNode, From, out bool UseExternalPassword) == true)
                            {
                                return;
                            }
                            useExternalPassword = UseExternalPassword;
#endif
                        }
                        AcceptAclient(token, netNode, ConnectionError, useExternalPassword, saveKey);
                    }, e =>
                    {
                        Log.Information($"用户[{m_user}]验证失败:{e.Message}");
                    });
                }
            }
            else
            {
                nickname = FindPlayerNameByGUID(m_token);
                AcceptAclient(m_token, netNode, ConnectionError);
            }
        }

        private string FindPlayerNameByGUID(string m_token)
        {
            try
            {
                // 尝试将token解析为GUID
                if (!Guid.TryParse(m_token, out Guid playerGuid))
                {
                    return "";
                }

                // 尝试从持久化数据中查找
                var subsystemGameInfo = GameManager.Project.FindSubsystem<SubsystemGameInfo>();
                if (subsystemGameInfo != null)
                {
                    var entityFileDir = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "PlayerEntities/");
                    var entityFilePath = Storage.CombinePaths(entityFileDir, $"{playerGuid}.json");

                    // 优先查找JSON格式的文件
                    if (Storage.FileExists(entityFilePath))
                    {
                        return LoadPlayerNameFromFile(entityFilePath, true);
                    }

                    // 如果JSON文件不存在，尝试查找DAT格式的文件
                    entityFilePath = Storage.CombinePaths(entityFileDir, $"{playerGuid}.dat");
                    if (Storage.FileExists(entityFilePath))
                    {
                        return LoadPlayerNameFromFile(entityFilePath, false);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"查找玩家名称时发生错误: {ex.Message}");
            }

            return "";
        }

        private string LoadPlayerNameFromFile(string filePath, bool isJson)
        {
            try
            {
                using (Stream stream = Storage.OpenFile(filePath, OpenFileMode.Read))
                {
                    var dict = new ValuesDictionary();

                    if (isJson)
                    {
                        StreamReader reader = new StreamReader(stream);
                        string jsonText = reader.ReadToEnd();
                        reader.Dispose();
                        dict.ApplyOverridesUseJson(jsonText, out byte[] data);
                    }
                    else
                    {
                        byte[] data = new byte[stream.Length];
                        stream.Read(data, 0, data.Length);
                        dict.ApplyOverridesUseMessagePack(data);
                    }

                    var playerDataDict = dict.GetValue<ValuesDictionary>("Data");
                    if (playerDataDict != null)
                    {
                        string playerName = playerDataDict.GetValue<string>("Name", "");
                        if (!string.IsNullOrEmpty(playerName))
                        {
                            return playerName;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"从文件 {filePath} 加载玩家名称时发生错误: {ex.Message}");
            }

            return "";
        }
        
        public void AcceptAclient(string token, NetNode netNode, StringBuilder ConnectionError, bool useExternalPassword = false, string saveKey = "")
        {
            Guid guid = Guid.Empty;
            if (!string.IsNullOrEmpty(token))
            {
                guid = new Guid(token);
            }
            var pwd2 = ProjectNet.subsystemGameInfo.WorldSettings.Password;
            var mList = ModsManager.ModList;
            foreach (ModEntity info in modInfos)
            {
                var find = mList.Find(x => x.Equals(info));
                if (find == null)
                {
                    ConnectionError.AppendLine($"服务器没有安装客户端Mod[{info.modInfo.Name}:{info.modInfo.Version}]");
                }
                else
                {
                    if (ProjectNet.IsReleaseVersion)
                    {
                        if (find.ResourcesMd5 != info.ResourcesMd5 && info.modInfo.PackageName != "survivalcraft")
                        {
                            ConnectionError.AppendLine($"资源包{info.modInfo.Name}校验不通过");
                            ConnectionError.AppendLine($"[服务端]{find.ResourcesMd5}");
                            ConnectionError.AppendLine($"[客户端]{info.ResourcesMd5}");
                        }
                    }
                }
            }
            foreach (var item in mList)
            {
                var find = modInfos.Find(x => x.Equals(item));
                if (find == null)
                {
                    ConnectionError.AppendLine($"客户端没有安装服务器Mod[{item.modInfo.Name}:{item.modInfo.Version}]");
                }
            }
            if (m_magic == verrifyMagic)
            {
                if (CommonLib.Net.Self.GUID == guid)
                {
                    ConnectionError.AppendLine("客户端和服务器token相同");
                    //当客户端和服务器token相同时，发送数据包，客户端显示token匹配对话框，让玩家修改重复的token                                      
                    var showTokenMatchDialogPackage = new ShowTokenMatchDialogPackage(token);
                    netNode.SendWriterFromPackage(showTokenMatchDialogPackage, From.Request, true);
                }
                else if (modInfos.Count != mList.Count)
                {
                    ConnectionError.AppendLine("客户端Mod数量和服务器Mod数量不一致");
                    if (mList.Count > 0)
                    {
                        int i = 1;
                        foreach (var m in mList)
                        {
                            ConnectionError.AppendLine($"[服务器]{i++}.{m.modInfo.Name}:{m.modInfo.Version}");
                        }
                    }
                    else
                    {
                        ConnectionError.AppendLine("[服务器]无");
                    }
                    if (modInfos.Count > 0)
                    {
                        int i = 1;
                        foreach (var m in modInfos)
                        {
                            ConnectionError.AppendLine($"[客户端]{i++}.{m.modInfo.Name}:{m.modInfo.Version}");
                        }
                    }
                    else ConnectionError.AppendLine("[客户端]无");
                }
                else if (netNode.Peers.FirstOrDefault(c => c != From && (c.GUID == guid || c.TokenId == m_tmp_token)) != null)
                {
                    ConnectionError.AppendLine("你的ID与服务器中某个在线玩家的ID相同");
                }
                else if (m_version != ProjectNet.Server_Version)
                {
                    ConnectionError.AppendLine("客户端和服务器版本不一致");
                }
                else if (ProjectNet.subsystemPlayers.BlackPlayerGuidList.ContainsKey(token.ToString()))
                {
                    ConnectionError.AppendLine("你已被禁止加入服务器");
                }
                else if (netNode.ClientCount >= ProjectNet.subsystemGameInfo.WorldSettings.MaxOnlinePlayerCount)
                {
                    ConnectionError.AppendLine("在线人数达到最大，拒绝加入");
                }
                else if (!string.IsNullOrEmpty(pwd2))
                {
#if NOGUI
                    // 使用自定义密码验证接口
                    if (Server.Event.PasswordValidationEventManager.ValidatePassword(m_password, pwd2, useExternalPassword, nickname, communityAccountId, From.Request.RemoteEndPoint.Address.ToString(), netNode, From, out string customErrorMessage))
                    {
                        if (!string.IsNullOrEmpty(customErrorMessage))
                        {
                            ConnectionError.AppendLine(customErrorMessage);
                        }
                    }
                    else if (!useExternalPassword && m_password != pwd2)
                    {
                        ConnectionError.AppendLine("房间密码验证错误");
                    }
#else
                    if (!useExternalPassword && m_password != pwd2)
                    {
                        ConnectionError.AppendLine("房间密码验证错误");
                    }
#endif
                }
                else if (string.IsNullOrEmpty(token))
                {
                    ConnectionError.AppendLine("身份信息验证错误");
                }
                if (ConnectionError.Length > 0)
                {
                    if (ModsManager.Configs.ContainsKey(saveKey)) //如果验证失败应该清理登录信息
                    {
                        ModsManager.Configs.Remove(saveKey);
                    }
                    netNode.SendWriterFromPackage(new ConnectionRejectPackage(ConnectionError.ToString()), From.Request, true);
                    Log.Information("Received connection request from " + From.IPPoint + ", rejected -- " + ConnectionError.ToString());
                }
                else
                {
                    netNode.pendingPeer = From.Request.Accept();
                    Client AddClient = netNode.CreateClient(netNode.pendingPeer, m_tmp_token, guid, communityAccountId, nickname);
                    var clientPackage = new ClientPackage(AddClient.ID, AddClient.TokenId, AddClient.GUID, AddClient.CommunityAccountId, AddClient.Nickname);
                    foreach (var c in netNode.Peers)
                    {
#if DEBUG
                        Log.Information($"通知Client[{c.ID}]新加入客户端{AddClient.ID}");
#endif
                        netNode.agreeOnPendingPeer.Add(c.ID);
                        netNode.SendWriterFromPackage(clientPackage, c.Peer, true);
                    }
                    Log.Information("Received connection request from " + From.IPPoint + ", accepted");
                    //同步Client列表
                    netNode.DeliveryEvent(null, null);
                }
            }
            else
            {
                netNode.SendWriterFromPackage(new ConnectionRejectPackage("无法识别的数据包头"), From.Request, true);
                Log.Information("无法识别的数据包头");
            }

        }

        public void ReadData(PackageStreamReader reader)
        {
            m_magic = reader.ReadInt32();
            m_version = reader.ReadString();
            m_password = reader.ReadString();
            m_user = reader.ReadString();
            m_tmp_token = reader.ReadGuid();
            m_token = reader.ReadString();
            byte count = reader.ReadByte();
            modInfos = new List<ModEntity>();
            for (int i = 0; i < count; i++)
            {
                ModEntity modEntity = new ModEntity();
                modEntity.ResourcesMd5 = reader.ReadString();
                modEntity.modInfo = new ModInfo();
                modEntity.modInfo.Name = reader.ReadString();
                modEntity.modInfo.PackageName = reader.ReadString();
                modEntity.modInfo.Version = reader.ReadString();
                modInfos.Add(modEntity);
            }
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_magic);
            writer.Write(m_version);
            writer.Write(m_password);
            writer.Write(m_user);
            writer.Write(m_tmp_token);
            writer.Write(m_token);
            writer.Write((byte)modInfos.Count);
            foreach (var m in modInfos)
            {
                writer.Write(m.ResourcesMd5);
                writer.Write(m.modInfo.Name);
                writer.Write(m.modInfo.PackageName);
                writer.Write(m.modInfo.Version);
            }
        }

    }
}
