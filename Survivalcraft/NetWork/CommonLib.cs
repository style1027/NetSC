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
        public const int MType_Local = 0,
                         MType_Server = 1,
                         MType_Client = 2;

        public const int DISCONNECT_TIMEOUT = 3000;

        public static NetNode Net = new NetNode();
        public static bool ReadyToPlay = false;

        public static Texture2D BlockTexture;

        public static WorkType WorkType
        {
            get
            {
                if (Net.IsServer) return WorkType.Server;
                if (Net.CurrentStage == NetNode.Stage.Connected) return WorkType.Client;
                return WorkType.Local;
            }
        }

        public static int MType
        {
            get
            {
                if (Net.IsServer) return 1;
                if (Net.CurrentStage == NetNode.Stage.Connected) return 2;
                return 0;
            }
        }


        public static DeliveryMethod GetDeliveryMethod(PackageFlag flag)
        {
            switch (flag)
            {
                case PackageFlag.ChangeBody:
                case PackageFlag.PlayerInput:
                    return DeliveryMethod.Unreliable;
                case PackageFlag.ChunkRequest:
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
            if (p.Flag == PackageFlag.ServerInfoRequest && WorkType == WorkType.Server && GameManager.Project != null)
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
            if (Uri.TryCreate("http://" + ip, UriKind.Absolute, out Uri uri))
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

		public static BinaryWriter GetWriter() => new BinaryWriter(new MemoryStream());

		public static BinaryReader GetReader(byte[] data) => new BinaryReader(new MemoryStream(data));

		public static byte[] Serialize(Action<BinaryWriter> f)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);
            f.Invoke(writer);
            return stream.ToArray();
        }

        public static void Deseralize(Action<BinaryReader> f, byte[] data)
        {
			var reader = new BinaryReader(new MemoryStream(data));
            f.Invoke(reader);
        }

        public static string GetNowProject(Project project)
        {
            var xElement = new XElement("Project");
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
            using (var outStream = new MemoryStream())
            {
                using (var zipStream = new GZipStream(outStream, CompressionLevel.Optimal, true))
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

            using (var inputStream = new MemoryStream(inputBytes))
            {
                using (var outStream = new MemoryStream())
                {
                    using (var zipStream = new GZipStream(inputStream, CompressionMode.Decompress))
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
            var pd = new PlayerData(GameManager.Project);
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
			var r = new BinaryReader(StreamDecompress(binaryReader.BaseStream));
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
		public static long GetMicroSeconds() => DateTime.Now.Ticks / 10000;

#if CHUNK_TIMER
		static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
#endif


        public static byte[] SerializeString(string msg)
        {
            var memoryStream = new MemoryStream();
            var binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write((byte)98);
            binaryWriter.Write((byte)76);
            binaryWriter.Write((byte)54);
            binaryWriter.Write((byte)32);
            binaryWriter.Write(msg);
            return memoryStream.ToArray();
        }
        public static string DeSerializeString(byte[] data)
        {
			var binaryReader = new BinaryReader(new MemoryStream(data));
            try
            {
                if (binaryReader.ReadByte() == 98 && binaryReader.ReadByte() == 76 && binaryReader.ReadByte() == 54 && binaryReader.ReadByte() == 32) return binaryReader.ReadString();
                return "";
            }
            catch
            {
                return "";
            }
        }

        public static byte[] SerializeServerInfo()
        {
            var memoryStream = new MemoryStream();
            var binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ProjectNet.Server_Version);
            binaryWriter.Write((byte)ProjectNet.subsystemPlayers.PlayersData.Count);
            binaryWriter.Write((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
            return memoryStream.ToArray();
        }

        public static void DeSerializeServerInfo(byte[] data, NetPlayScreen.Connect connect)
        {
			var binaryReader = new BinaryReader(new MemoryStream(data));
            connect.version = binaryReader.ReadString();
            connect.playerCount = binaryReader.ReadByte();
            connect.gameMode = (GameMode)binaryReader.ReadByte();
        }

        public static byte[] SerializeSetPlayerData(string nickname, string CharacterSkinName, PlayerClass playerClass)
        {
            var memoryStream = new MemoryStream();
            var binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(nickname);
            binaryWriter.Write(CharacterSkinName);
            binaryWriter.Write((byte)playerClass);
            return memoryStream.ToArray();
        }

        public static void WriteEditItem(NetDataWriter w, EditableItemType editableItemType, bool isEditAsItem, int slotIndex, CellFace cellFace, object obj)
        {
            w.Put((byte)((int)editableItemType | (isEditAsItem ? 128 : 0)));
            if (isEditAsItem)
            {
                w.Put(slotIndex);
            }
            else
            {
                w.PutCellFace(cellFace);
            }
            switch (editableItemType)
            {
                case EditableItemType.MemoryBank:
                    {
                        MemoryBankData memoryBankData = (MemoryBankData)obj;
                        w.PutBytesWithLength(memoryBankData.Data.Array);
                        break;
                    }
                case EditableItemType.AdjustableDelayGate:
                    {
                        int delay = (int)obj;
                        w.Put(delay);
                        break;
                    }
                case EditableItemType.Battery:
                    {
                        int delay = (int)obj;
                        w.Put(delay);
                        break;
                    }
                case EditableItemType.Piston:
                    {
                        int delay = (int)obj;
                        w.Put(delay);
                        break;
                    }
                case EditableItemType.TruthTable:
                    {
                        TruthTableData truthTableData = (TruthTableData)obj;
                        w.PutBytesWithLength(truthTableData.Data);
                        break;
                    }
                default: break;
            }
        }

        public static void RecieveEditItem(Package package, string guid)
        {
            var r = package.Reader;
            byte flag = r.GetByte();
            EditableItemType editableItemType = (EditableItemType)(flag & 127);
            bool isEditAsItem = (flag & 128) != 0;
            int slotIndex = 0;
            int ID = 0;
            CellFace cellFace = default;
            if (isEditAsItem)
            {
                slotIndex = r.GetInt();
                ID = r.GetInt();
            }
            else
            {
                cellFace = r.GetCellFace();
            }
            var inventory = ProjectNet.subsystemPlayers.ComponentPlayers.FirstOrDefault(p => p.Guid == guid)?.ComponentMiner.Inventory;
            switch (editableItemType)
            {
                case EditableItemType.MemoryBank:
                    {
                        MemoryBankData memoryBankData = new MemoryBankData();
                        byte[] mdata = r.GetBytesWithLength();
                        for (int i = 0; i < mdata.Length; i++)
                            memoryBankData.Write(i, mdata[i]);
                        
                        SubsystemMemoryBankBlockBehavior memoryBankBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemMemoryBankBlockBehavior>();
                        if (!isEditAsItem)
                        {
                            if (memoryBankBlockBehavior.m_blocksData.TryGetValue(cellFace.Point, out MemoryBankData bankData))
                            {
                                memoryBankBlockBehavior.m_blocksData[cellFace.Point] = memoryBankData;
                            }
                            else
                            {
                                memoryBankBlockBehavior.m_blocksData.Add(cellFace.Point, memoryBankData);
                            }
                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
                        }
                        else
                        {
                            MemoryBankData memoryBank = memoryBankBlockBehavior.GetItemData(ID);
                            if (memoryBank != null)
                            {
                                memoryBank = (MemoryBankData)memoryBankData.Copy();
                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), ID);
                                inventory.RemoveSlotItems(slotIndex, 1);
                                inventory.AddSlotItems(slotIndex, value2, 1);
                            }
                            else
                            {
                                int newID = memoryBankBlockBehavior.StoreItemDataAtUniqueId(memoryBankData);
                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), newID);
                                inventory.RemoveSlotItems(slotIndex, 1);
                                inventory.AddSlotItems(slotIndex, value2, 1);
                            }
                        }
                        break;
                    }
                case EditableItemType.AdjustableDelayGate:
                    {
                        if (!isEditAsItem)
                        {
                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
                        }
                        else
                        {
                            inventory.RemoveSlotItems(slotIndex, 1);
                            inventory.AddSlotItems(slotIndex, ID, 1);
                        }
                        break;
                    }
                case EditableItemType.Battery:
                    {
                        if (!isEditAsItem)
                        {
                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
                        }
                        else
                        {
                            inventory.RemoveSlotItems(slotIndex, 1);
                            inventory.AddSlotItems(slotIndex, ID, 1);
                        }
                        break;
                    }
                case EditableItemType.Piston:
                    {
                        if (!isEditAsItem)
                        {
                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
                        }
                        else
                        {
                            inventory.RemoveSlotItems(slotIndex, 1);
                            inventory.AddSlotItems(slotIndex, ID, 1);
                        }
                        break;
                    }

                case EditableItemType.TruthTable:
                    {
                        TruthTableData truthTableData = new TruthTableData
                        {
                            Data = r.GetBytesWithLength()
                        };
                        SubsystemTruthTableCircuitBlockBehavior truthTableCircuitBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>();
                        if (!isEditAsItem)
                        {
                            if (truthTableCircuitBlockBehavior.m_blocksData.TryGetValue(cellFace.Point, out TruthTableData bankData))
                            {
                                truthTableCircuitBlockBehavior.m_blocksData[cellFace.Point] = truthTableData;
                            }
                            else
                            {
                                truthTableCircuitBlockBehavior.m_blocksData.Add(cellFace.Point, truthTableData);
                            }
                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
                        }
                        else
                        {
                            TruthTableData truth = truthTableCircuitBlockBehavior.GetItemData(ID);
                            if (truth != null)
                            {
                                truth = (TruthTableData)truthTableData.Copy();
                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), ID);
                                inventory.RemoveSlotItems(slotIndex, 1);
                                inventory.AddSlotItems(slotIndex, value2, 1);
                            }
                            else
                            {
                                int newID = truthTableCircuitBlockBehavior.StoreItemDataAtUniqueId(truthTableData);
                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), newID);
                                inventory.RemoveSlotItems(slotIndex, 1);
                                inventory.AddSlotItems(slotIndex, value2, 1);
                            }
                        }
                        break;
                    }
                default: break;
            }
        }

        public static void DeSerializeSetPlayerData(byte[] data, string PlayerGuid)
        {
            var binaryReader = new BinaryReader(new MemoryStream(data));
            string nickname = binaryReader.ReadString();
            string CharacterSkinName = binaryReader.ReadString();
            var playerClass = (PlayerClass)binaryReader.ReadByte();
            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == PlayerGuid).FirstOrDefault();
            if (playerData == null)
            {
                return;
            }
            playerData.Name = nickname;
            playerData.CharacterSkinName = CharacterSkinName;
        }
    }
}
