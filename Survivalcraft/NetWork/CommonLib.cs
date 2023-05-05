using System;
using System.Net;
using System.IO;
using Engine;
using GameEntitySystem;
using System.Xml.Linq;
using System.IO.Compression;
using System.Linq;
using Engine.Graphics;
using TemplatesDatabase;
using LiteNetLib.Utils;
using System.Collections.Generic;
using Game.NetWork.Packages;

namespace Game.NetWork
{
    public static class CommonLib
    {
#if DEBUG
        public const int DISCONNECT_TIMEOUT = 900000;
#else
        public const int DISCONNECT_TIMEOUT = 5000;
#endif

        public static NetNode Net = new NetNode();

        public static Texture2D BlockTexture;

        public static bool IsOfflineMode;

        public static Guid UserId { get; private set; }

        private static WorkType m_workType;

        public static WorkType WorkType
        {
            get
            {
                return m_workType;
            }
            set
            {
                if (value != WorkType.Client)
                {
                    IsOfflineMode = true;
                }
                m_workType = value;
                UserId = new Guid(IsOfflineMode ? SettingsManager.OfflineToken : SettingsManager.CommunityAccessToken);
            }
        }

        public static bool IsWorkTypeValid()
        {
            return WorkType == GetCurrentWorkType();
        }

        public static WorkType GetCurrentWorkType()
        {
            if (Net.IsServer) return WorkType.Server;
            if (Net.CurrentStage == NetNode.Stage.Connected) return WorkType.Client;
            return WorkType.Local;
        }

        public static ComponentPlayer MainPlayer
        {
            get
            {
                if (GameManager.Project != null && Net.Self != null)
                {
                    return GameManager.Project.FindSubsystem<SubsystemPlayers>().ComponentPlayers.FirstOrDefault(p => p.PlayerData.PlayerGUID == Net.Self.GUID);
                }
                return null;
            }
        }
        public static bool StartServer()
        {
            IsOfflineMode = true;
            WorkType = WorkType.Server;
            bool flag =  Net.StartServer(SettingsManager.ServerPort, SettingsManager.BroadcastPort);
            if (!flag) WorkType = WorkType.Local;
            return flag;
        }

        public static NetDataWriter GetWriter(PackageStreamWriter writer,out int size)
        {
            byte[] data = writer.Data();
            NetDataWriter tmp = new NetDataWriter();
            tmp.PutBytesWithLength(data);
            size = data.Length;
            return tmp;
        }

        public static PackageStreamReader GetReader(NetDataReader reader)
        {
            return new PackageStreamReader(reader.GetBytesWithLength());
        }

        /// <summary>
        /// 写入服务器信息
        /// </summary>
        /// <param name="w"></param>
        public static void WriteServerInfo(NetDataWriter w)
        {
            w.Put(ProjectNet.Server_Version);
            w.Put((ushort)(Net.ClientCount));
            w.Put(ProjectNet.subsystemGameInfo.WorldSettings.MaxOnlinePlayerCount);
            w.Put((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);

#if NOGUI
            bool needPassword = (string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.Password) == false); //|| Game.Server.Plugins.PasswordCore.IsUse;
            w.Put(needPassword);
#else
            w.Put(!string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.Password));
#endif


            w.Put(ProjectNet.subsystemGameInfo.WorldSettings.IsNeedCommunityLogin);
            w.Put(ProjectNet.subsystemTimeOfDay.CalculateTimeOfDay());
        }

        public static void ReadServerInfo(NetPlayScreen.Connect c, NetDataReader r, System.Diagnostics.Stopwatch s, IPEndPoint ip, bool isLocal = false)
        {           
            c.version = r.GetString();
            c.playerCount = r.GetUShort();
            c.maxCount = r.GetUShort();
            c.gameMode = (GameMode)r.GetByte();
            c.HasPassword = r.GetBool();
            c.IsNeedLoginCommunity = r.GetBool();
            c.TimeOfDay = r.GetFloat();
            c.state = NetPlayScreen.ConnectState.Avaliable;
            c.usedTime = s.ElapsedMilliseconds;
            if (isLocal)
            {
                c.name = "[本地] " + c.name;
                c.ip = ip.Address.ToString() + ":" + ip.Port;
            }
        }


        public static string GetInnerIp()
        {
            var ipHost = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (var ip in ipHost)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return ipHost[0].ToString();
        }

        public static bool Resolve(string ip, out IPEndPoint ep)
        {
            if (Uri.TryCreate("http://" + ip, UriKind.Absolute, out Uri uri))
            {
                int port = uri.IsDefaultPort ? SettingsManager.ServerPort : uri.Port;
                if (IPAddress.TryParse(uri.Host, out IPAddress addr))
                {
                    ep = new IPEndPoint(addr, port);
                    return true;
                }
                var entry = Dns.GetHostEntry(uri.Host);
                if (entry.AddressList.Length > 0)
                {
                    ep = new IPEndPoint(entry.AddressList[0], port);
                    return true;
                }
            }
            ep = null;
            return false;
        }

        public static byte[] GetNowProject(Project project)
        {
            if (project is ProjectNet net)
            {
                net.SendToClientMode = true;
                ValuesDictionary rootNode = new ValuesDictionary();
                var projData = project.Save();
                projData.EntityDataList.EntitiesData.Clear();
                projData.Save(rootNode);
                byte[] data = rootNode.ToMessagePack();
                net.SendToClientMode = false;
                return data;
            }
            return null;
        }

        public static byte[] Compress(Stream stream)
        {
            stream.Position = 0L;
            byte[] data = new byte[stream.Length];
            stream.Read(data, 0, (int)stream.Length);
            return Compress(data);
        }

        public static byte[] Compress(byte[] datas)
        {
            byte[] data = null;
            using (var outStream = new MemoryStream())
            {
                using (var zipStream = new DeflateStream(outStream, CompressionMode.Compress))
                {
                    zipStream.Write(datas, 0, datas.Length);
                }
                data = outStream.ToArray();
            }
            return data;
        }

        public static byte[] Decompress(byte[] inputBytes)
        {
            var outStream = new MemoryStream();
            using (var inputStream = new MemoryStream(inputBytes))
            {
                using (var zipStream = new DeflateStream(inputStream, CompressionMode.Decompress))
                {
                    zipStream.CopyTo(outStream);
                    zipStream.Close();
                }
            }
            return outStream.ToArray();
        }

        public static string SerializeVDict(ValuesDictionary dict)
        {
            var elem = new XElement("Values");
            dict.Save(elem);
            return XmlUtilities.XmlUtils.SaveXmlToString(elem, true);
        }

        public static ValuesDictionary ReadVDict(string str)
        {
            var dict = new ValuesDictionary();
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(str, true);
            dict.ApplyOverrides(elem);
            return dict;
        }


		/// <summary>
		/// 获取时间戳，单位0.1ms
		/// </summary>
		/// <returns></returns>
		public static long GetMicroSeconds() => DateTime.Now.Ticks / 10000;

#if CHUNK_TIMER
		static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
#endif
    }
}
