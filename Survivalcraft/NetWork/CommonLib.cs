using System;
using System.Net;
using System.IO;
using Engine;
using System.Collections.Generic;
using GameEntitySystem;
using System.Xml.Linq;
using System.IO.Compression;
using System.Linq;
using Engine.Graphics;
using System.Globalization;

using LiteNetLib;
using TemplatesDatabase;
using LiteNetLib.Utils;

namespace Game.NetWork
{
    public static class CommonLib
    {
        public const int MType_Local = 0;
        public const int MType_Server = 1;
        public const int MType_Client = 2;

        public const int DISCONNECT_TIMEOUT = 3000;

        public static NetNode Net = new NetNode();
        public static bool ReadyToPlay = false;

        public static Texture2D BlockTexture;

        public static WorkType WorkType
        {
            get
            {
                if (Net.IsServer) return WorkType.Server;
                else if (Net.CurrentStage == NetNode.Stage.Connected) return WorkType.Client;
                else return WorkType.Local;
            }
        }

        public static int MType
        {
            get
            {
                if (Net.IsServer) return 1;
                else if (Net.CurrentStage == NetNode.Stage.Connected) return 2;
                else return 0;
            }
        }


        public static DeliveryMethod GetDeliveryMethod(PackageFlag flag)
        {
            switch (flag)
            {
                case PackageFlag.ChangeBody:
                case PackageFlag.PlayerInput:
                case PackageFlag.ChunkRequest:
                    return DeliveryMethod.Unreliable;
                case PackageFlag.ChunkReply:
                case PackageFlag.RemovePickableRequest:
                case PackageFlag.ChangeEditableRequest:
                    return DeliveryMethod.ReliableUnordered;
                case PackageFlag.AddPickable:
                case PackageFlag.RemovePickable:
                default:
                    return DeliveryMethod.ReliableOrdered;
            }
        }

        public static void ReplyServerInfo(IPEndPoint ep, Package p)
        {
            if (p.Flag == PackageFlag.ServerInfoRequest && CommonLib.WorkType == WorkType.Server && GameManager.Project != null)
            {
                Net.netManager.SendUnconnectedMessage(Net.MakePackage(PackageFlag.ServerInfoReply, w =>
                {
                    w.Put(ProjectNet.Server_Version);
                    w.Put((byte)ProjectNet.subsystemPlayers.PlayersData.Count);
                    w.Put((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
                }).Writer, ep);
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
            if (Uri.TryCreate(string.Format("http://{0}", ip), UriKind.Absolute, out Uri uri))
            {
                int port = uri.IsDefaultPort ? 8080 : uri.Port;
                if (IPAddress.TryParse(ip, out IPAddress addr))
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

        public static BinaryWriter GetWriter()
        {
            return new BinaryWriter(new MemoryStream());
        }

        public static BinaryReader GetReader(byte[] data)
        {
            return new BinaryReader(new MemoryStream(data));
        }

        public static byte[] Serialize(Action<BinaryWriter> f)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);
            f.Invoke(writer);
            return stream.ToArray();
        }

        public static void Deseralize(Action<BinaryReader> f, byte[] data)
        {
            var stream = new MemoryStream(data);
            var reader = new BinaryReader(stream);
            f.Invoke(reader);
        }

        public static string GetNowProject(Project project)
        {
            XElement xElement = new XElement("Project");
            project.Save().Save(xElement);
            return xElement.ToString();
        }

        public static Stream StreamCompress(Stream input)
        {
            return new GZipStream(input, CompressionLevel.Optimal, true);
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
            using (MemoryStream outStream = new MemoryStream())
            {
                using (GZipStream zipStream = new GZipStream(outStream, CompressionLevel.Optimal, true))
                {
                    zipStream.Write(datas, 0, datas.Length);
                    zipStream.Close(); //很重要，必须关闭，否则无法正确解压
                    return outStream.ToArray();
                }
            }
        }
        
        public static Stream StreamDecompress(Stream input)
        {
            return new GZipStream(input, CompressionMode.Decompress);
        }

        public static byte[] Decompress(byte[] inputBytes)
        {

            using (MemoryStream inputStream = new MemoryStream(inputBytes))
            {
                using (MemoryStream outStream = new MemoryStream())
                {
                    using (GZipStream zipStream = new GZipStream(inputStream, CompressionMode.Decompress))
                    {
                        zipStream.CopyTo(outStream);
                        zipStream.Close();
                        return outStream.ToArray();
                    }
                }
            }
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

        public static string SerializePlayerData(PlayerData pd)
        {
            var vd = new ValuesDictionary();
            pd.Save(vd);
            return SerializeVDict(vd);
        }

        public static PlayerData DeseralizePlayerData(string str)
        {
            var vd = ReadVDict(str);
            PlayerData pd = new PlayerData(GameManager.Project);
            pd.Load(vd);
            return pd;
        }

        public static string SerializeEntity(Entity entity)
        {
            var elem = new XElement("Values");
            var data = GameManager.Project.SaveEntities(new Entity[] { entity });
            data.EntitiesData[0].Save(elem);
            var tag = entity.FindComponent<ComponentNetworkTag>();
            if (tag != null)
            {
                elem.SetAttributeValue("NetworkId", tag.Id.ToString());
            }
            else
            {
                throw new Exception("sending entity without network id");
            }
            return XmlUtilities.XmlUtils.SaveXmlToString(elem, true);
        }

        public static Entity DeserializeEntity(string str)
        {
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(str, true);
			var data = new EntityDataList
			{
				EntitiesData = new List<EntityData>(1)
			};
			data.EntitiesData.Add(new EntityData(DatabaseManager.GameDatabase, elem));
            var entity = GameManager.Project.LoadEntities(data)[0];
            if (elem.Attribute("NetworkId") != null)
            {
                SubsystemInventories.AddNetworkTag(entity, ushort.Parse(elem.Attribute("NetworkId").Value));
            }
            return entity;
        }

        public static void WriteTerrainChunk(BinaryWriter binaryWriter, TerrainChunk chunk)
        {
            var s = StreamCompress(binaryWriter.BaseStream);
            var w = new BinaryWriter(s);
            for (int i = 0; i < 65535; i++)
            {
                w.Write(chunk.Cells[i]);
            }
            for (int i = 0; i < 256; i++)
            {
                w.Write(chunk.Shafts[i]);
            }
            s.Close();
        }

        public static void ReadTerrainChunk(BinaryReader binaryReader, TerrainChunk terrainChunk)
        {
            var s = StreamDecompress(binaryReader.BaseStream);
            var r = new BinaryReader(s);
            for (int i = 0; i < 65535; i++)
            {
                terrainChunk.SetCellValueFast(i, r.ReadInt32());
            }
            for (int i = 0; i < 256; i++)
            {
                terrainChunk.Shafts[i] = r.ReadInt32();
            }
        }

        /// <summary>
        /// 获取时间戳，单位0.1ms
        /// </summary>
        /// <returns></returns>
        public static long GetMicroSeconds()
        {
            return DateTime.Now.Ticks / 10000;
        }

#if CHUNK_TIMER
        static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
#endif

        //public static void DeSerializeTerrainChunk(byte[] data, Client client = null)
        //{
        //    MemoryStream memoryStream = new MemoryStream(data);
        //    BinaryReader binaryReader = new BinaryReader(memoryStream);
        //    Point2 point2 = ReadPoint2(binaryReader);
        //    bool IsRequest = binaryReader.ReadBoolean();
        //    if (!IsRequest)
        //    {
        //        if (TerrainUpdater.waitUpdateFromNetChunks.TryGetValue(point2, out TerrainChunk terrainChunk))
        //        {
        //            ReadTerrainChunk(binaryReader, terrainChunk);
        //            terrainChunk.ThreadState = TerrainChunkState.InvalidLight;
        //            terrainChunk.ModificationCounter = 65535;
        //            ProjectNet.subsystemTerrain.TerrainSerializer.SaveChunk(terrainChunk);
        //            TerrainUpdater.waitUpdateFromNetChunks.Remove(point2);
        //        }
        //    }
        //    else
        //    {
        //        AsyncDispatcher.Dispatch(UpdateChunk(point2, client));
        //    }
        //}


        public static byte[] SerializeString(string msg)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write((byte)98);
            binaryWriter.Write((byte)76);
            binaryWriter.Write((byte)54);
            binaryWriter.Write((byte)32);
            binaryWriter.Write(msg);
            return memoryStream.ToArray();
        }
        public static string DeSerializeString(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            try
            {
                if (binaryReader.ReadByte() == 98 && binaryReader.ReadByte() == 76 && binaryReader.ReadByte() == 54 && binaryReader.ReadByte() == 32) return binaryReader.ReadString();
                else return "";
            }
            catch
            {
                return "";
            }
        }
        //发生操作数据包
        //public static void SendOpratePackage(byte[] data, PackageFlag flag, DeliveryMethod? method = null)
        //{
        //    Package package = Net.MakePackage(flag, data);
        //    switch (MType)
        //    {
        //        case MType_Server:
        //            break;
        //        case MType_Client:
        //            Net.SendPackage(package, Net.Server, method);
        //            break;
        //    }
        //}


        public static byte[] SerializeServerInfo()
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ProjectNet.Server_Version);
            binaryWriter.Write((byte)ProjectNet.subsystemPlayers.PlayersData.Count);
            binaryWriter.Write((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
            return memoryStream.ToArray();
        }

        public static void DeSerializeServerInfo(byte[] data, NetPlayScreen.Connect connect)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            connect.version = binaryReader.ReadString();
            connect.playerCount = binaryReader.ReadByte();
            connect.gameMode = (GameMode)binaryReader.ReadByte();
        }

        public static void DeSerializeStartFlu(byte[] data, ComponentPlayer componentPlayer)
        {
            componentPlayer.ComponentFlu.StartFlu();
        }
        public static void DeSerializeSneeze(byte[] data, ComponentPlayer componentPlayer)
        {
            componentPlayer.ComponentFlu.Sneeze();
        }
        public static void DeSerializeFluEffect(byte[] data, ComponentPlayer componentPlayer)
        {
            componentPlayer.ComponentFlu.FluEffect();
        }

        public static byte[] SerializeSetPlayerData(string nickname, string CharacterSkinName, PlayerClass playerClass)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(nickname);
            binaryWriter.Write(CharacterSkinName);
            binaryWriter.Write((byte)playerClass);
            return memoryStream.ToArray();
        }

        public static void DeSerializeSetPlayerData(byte[] data, string PlayerGuid)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            string nickname = binaryReader.ReadString();
            string CharacterSkinName = binaryReader.ReadString();
            PlayerClass playerClass = (PlayerClass)binaryReader.ReadByte();
            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == PlayerGuid).FirstOrDefault();
            if (playerData != null)
            {
                playerData.Name = nickname;
                playerData.CharacterSkinName = CharacterSkinName;
            }
        }
    }
}
