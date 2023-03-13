using Engine;
using LiteNetLib.Utils;
using LiteNetLib;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Newtonsoft.Json.Linq;
using static Game.SubsystemPathfinding;
using System.Linq;

namespace Game.NetWork.Packages
{
    public class ConnectionRequestPackage : IPackage
    {

        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.NotConnected;
        const int verrifyMagic = 9421523;//校验码
        int magic;
        Guid userId;
        string version;
        string password;
        List<ModEntity> modInfos;

        string token = string.Empty;
        string nickname = string.Empty;
        string communityAccountId = string.Empty;

        public ConnectionRequestPackage() { }

        public ConnectionRequestPackage(Guid uid, string serverVersion, string passwd, List<ModEntity> modEntities)
        {
            if (passwd == null) passwd = string.Empty;
            if (serverVersion == null) serverVersion = string.Empty;

            magic = verrifyMagic;
            userId = uid;
            version = serverVersion;
            password = passwd;
            modInfos = new List<ModEntity>();
            modInfos.AddRange(modEntities);
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            token = userId.ToString().Replace("-", "");
            StringBuilder ConnectionError = new StringBuilder();
            if (ProjectNet.project.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin)
            {
                WebManager.Get(SPMBoxExternalContentProvider.m_redirectUri + "/com/checkuser?token=" + token, null, null, new CancellableProgress(), data =>
                {
                    string ret = Encoding.UTF8.GetString(data);
                    SimpleJson.JsonObject jsonObj = (SimpleJson.JsonObject)SimpleJson.SimpleJson.DeserializeObject(ret);
                    if (jsonObj["code"].ToString() != "200")
                    {
                        ConnectionError.AppendLine("用户校验失败，请重新登录社区");
                    }
                    else
                    {
                        SimpleJson.JsonObject dataInfo = (jsonObj["data"] as SimpleJson.JsonObject);
                        nickname = dataInfo["nickname"].ToString();
                        communityAccountId = dataInfo["id"].ToString();
                        if (string.IsNullOrEmpty(nickname))
                        {
                            nickname = "Anonymous_" + (new Engine.Random()).Int(10000, 99999);
                        }
                        Log.Information($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}[{From.IPPoint}]用户登录名称[{nickname}]，ID[{communityAccountId}]");
#if NOGUI
                            if (Game.Server.Plugins.PasswordCore.IsUse && Game.Server.Plugins.PasswordCore.GetPassword(nickname) != pwd)
                            {
                                request.Reject();
                                var w = new NetDataWriter();
                                w.Put((byte)PackageFlag.ConnectionReject);
                                w.Put($"不好意思，你的密码错误");
                                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                                Log.Information($"玩家 {nickname} 的密码输入错误: {pwd}");
                                return;
                            }

                            if (Game.Server.BanManager.IsBan(nickname, request.RemoteEndPoint.Address.ToString()) == true)
                            {
                                request.Reject();
                                var w = new NetDataWriter();
                                w.Put((byte)PackageFlag.ConnectionReject);
                                w.Put($"不好意思，你已经被封号了");
                                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                                Log.Information($"玩家 {nickname} 在封禁列表里面，拒绝其连接请求");
                                return;
                            }

#endif
                    }

                    AcceptAclient(netNode, ConnectionError);

                }, e =>
                {
                    DialogsManager.Alert(e.Message);
                });
            }
            else
            {
                AcceptAclient(netNode, ConnectionError);
            }
        }
        public void AcceptAclient(NetNode netNode, StringBuilder ConnectionError)
        {
            var pwd2 = ProjectNet.subsystemGameInfo.WorldSettings.Password;
            string token = userId.ToString().Replace("-", "");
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
                    if (find.ResourcesMd5 != info.ResourcesMd5)
                    {
                        ConnectionError.AppendLine($"资源包{info.modInfo.PackageName}校验不通过");
                        ConnectionError.AppendLine($"[服务端]{find.ResourcesMd5}");
                        ConnectionError.AppendLine($"[客户端]{info.ResourcesMd5}");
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
            if (magic == verrifyMagic)
            {
                if (userId == CommonLib.UserId)
                {
                    ConnectionError.AppendLine("客户端和服务器token相同");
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
                else if (netNode.Peers.Where(c => c != From && c.GUID == userId).FirstOrDefault() != null)
                {
                    ConnectionError.AppendLine("你的ID与服务器中某个在线玩家的ID相同");
                }
                else if (version != ProjectNet.Server_Version)
                {
                    ConnectionError.AppendLine("客户端和服务器版本不一致");
                }
                else if (ProjectNet.subsystemPlayers.BlackPlayerGuidList.Contains(userId.ToString()))
                {
                    ConnectionError.AppendLine("你已被禁止加入服务器");
                }
                else if (netNode.ClientCount >= ProjectNet.subsystemGameInfo.WorldSettings.MaxOnlinePlayerCount)
                {
                    ConnectionError.AppendLine("在线人数达到最大，拒绝加入");
                }
                else if (!string.IsNullOrEmpty(pwd2) && password != pwd2)
                {
                    ConnectionError.AppendLine("密码验证错误");
                }
                if (ConnectionError.Length > 0)
                {
                    netNode.SendWriterFromPackage(new ConnectionRejectPackage(ConnectionError.ToString()), From.Request, true);
                }
                else
                {
                    netNode.pendingPeer = From.Request.Accept();
                    Client AddClient = netNode.CreateClient(netNode.pendingPeer, userId, communityAccountId, nickname);
                    var clientPackage = new ClientPackage(AddClient.ID, AddClient.GUID, AddClient.CommunityAccountId, AddClient.Nickname);
                    foreach (var c in netNode.Peers)
                    {
                        netNode.agreeOnPendingPeer.Add(c.ID);
                        netNode.SendWriterFromPackage(clientPackage, c.Peer, true);
                    }
                    Log.Information("Received connection request from " + From.IPPoint + ", " + (netNode.pendingPeer != null ? "accepted" : "rejected -- " + ConnectionError.ToString()));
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
            magic = reader.ReadInt32();
            userId = reader.ReadGuid();
            version = reader.ReadString();
            password = reader.ReadString();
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
            writer.Write(magic);
            writer.Write(userId);
            writer.Write(version);
            writer.Write(password);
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
