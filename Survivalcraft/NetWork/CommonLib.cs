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
        public const int DISCONNECT_TIMEOUT = 3000;

        public static NetNode Net = new NetNode();

        public static bool ReadyToPlay = false;

        public static Texture2D BlockTexture;

        public static bool IsOfflineMode;

        public static string UserId => IsOfflineMode ? SettingsManager.OfflineToken : SettingsManager.ScpboxAccessToken;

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
                    return GameManager.Project.FindSubsystem<SubsystemPlayers>().ComponentPlayers.FirstOrDefault(p => p.Guid == Net.Self.GUID);
                }
                return null;
            }
        }

        public static bool IsServerPackage(PackageFlag flag)
        {
            return flag >= PackageFlag.DiscoveryReply;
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

        public static void StartServer()
        {
            IsOfflineMode = true;
            Net.OnUnconnectedRecieve += ReplyServerInfo;
            Net.OnBroadcastRecieve += ReplyDiscoveryRequest;
#if NOGUI
            Net.StartServer(SettingsManager.ServerPort, null);
#else
            Net.StartServer(SettingsManager.ServerPort, SettingsManager.DefaultBroadcastPort);
#endif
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

        public static void ReplyDiscoveryRequest(IPEndPoint ep, Package p)
        {
            if (p.Flag == PackageFlag.DiscoveryRequest && WorkType == WorkType.Server && GameManager.Project != null)
            {
                Net.netManager.SendUnconnectedMessage(Net.MakePackage(PackageFlag.DiscoveryReply, w =>
                {
                    w.Put(GameManager.WorldInfo.WorldSettings.Name);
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
                int port = uri.IsDefaultPort ? SettingsManager.DefaultServerPort : uri.Port;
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

        public static void SendEditItemRequest(EditableItemType editableItemType, bool isEditAsItem, int slotIndex, CellFace cellFace, object obj)
        {
            Net.SendPackage(PackageFlag.ChangeEditableRequest, w =>
            {
                WriteEditItem(w, editableItemType, isEditAsItem, slotIndex, cellFace, obj);
            });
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
            PutEditItemData(w, editableItemType, obj);
        }

        public static void PutEditItemData(NetDataWriter w, EditableItemType type, object obj)
        {
            switch (type)
            {
                case EditableItemType.TruthTable:
                case EditableItemType.MemoryBank:
                    {
                        WriteEditableItemData(w, (IEditableItemData)obj);
                        break;
                    }
                case EditableItemType.AdjustableDelayGate:
                case EditableItemType.Battery:
                    {
                        int delay = (int)obj;
                        w.Put((byte)delay);
                        break;
                    }
                case EditableItemType.Piston:
                    {
                        w.Put((int)obj);
                        break;
                    }
                default: break;
            }
        }

        public static object GetEditItemData(NetDataReader r, EditableItemType type)
        {
            switch (type)
            {
                case EditableItemType.TruthTable:
                case EditableItemType.MemoryBank:
                    return ReadEditableItemData(r, type);
                case EditableItemType.AdjustableDelayGate:
                case EditableItemType.Battery:
                    return r.GetByte();
                case EditableItemType.Piston:
                    return r.GetInt();
                default:
                    return null;
            }
        }

        public static void WriteEditableItemData(NetDataWriter w, IEditableItemData data)
        {
            if (data is MemoryBankData m)
            {
                w.PutBytesWithLength(m.Data.Array);
            }
            else if (data is TruthTableData t)
            {
                w.PutBytesWithLength(t.Data);
            }
        }

        public static IEditableItemData ReadEditableItemData(NetDataReader r, EditableItemType type)
        {
            IEditableItemData result;
            switch (type)
            {
                case EditableItemType.MemoryBank:
                    {
                        var data = new MemoryBankData();
                        byte[] mdata = r.GetBytesWithLength();
                        data.Data = new DynamicArray<byte>(mdata);
                        result = data;
                        break;
                    }
                case EditableItemType.TruthTable:
                    {
                        TruthTableData truthTableData = new TruthTableData();
                        truthTableData.Data = r.GetBytesWithLength();
                        result = truthTableData;
                        break;
                    }
                default:
                    return null;
            }
            return result;
        }

        public static void ReplaceDataAtSlot(IInventory inventory, int slotIndex, Func<int, int> newData)
        {
            int value = inventory.GetSlotValue(slotIndex);
            int count = inventory.GetSlotCount(slotIndex);
            inventory.RemoveSlotItems(slotIndex, count);
            inventory.AddSlotItems(slotIndex, Terrain.ReplaceData(value, newData(Terrain.ExtractData(value))), count);
        }

        public static void UpdateElectricGate(Project project, CellFace cellFace)
        {
            SubsystemElectricity subsystemElectricity = project.FindSubsystem<SubsystemElectricity>(throwOnError: true);
            ElectricElement electricElement = subsystemElectricity.GetElectricElement(cellFace.X, cellFace.Y, cellFace.Z, cellFace.Face);
            if (electricElement != null)
            {
                subsystemElectricity.QueueElectricElementForSimulation(electricElement, subsystemElectricity.CircuitStep + 1);
            }
        }

        public static void SendUpdateElectricBlock(CellFace cellFace)
        {
            Net.SendPackage(PackageFlag.UpdateElectricBlock, w => w.PutCellFace(cellFace));
        }

        public static void RecieveUpdateElectricBlock(Package p, Project project)
        {
            var cellface = p.Reader.GetCellFace();
            UpdateElectricGate(project, cellface);
        }

        public static void SendChangeEditableItemData(int id, IEditableItemData data)
        {
            Net.SendPackage(PackageFlag.ChangeEditableItemData, w =>
            {
                w.Put((byte)(1 | ((data is MemoryBankData ? 1 : 0) << 1)));
                w.Put((ushort)id);
                WriteEditableItemData(w, data);
            });
        }

        public static void SendChangeEditableItemData(Point3 point, IEditableItemData data)
        {
            Net.SendPackage(PackageFlag.ChangeEditableItemData, w =>
            {
                w.Put((byte)((data is MemoryBankData ? 1 : 0) << 1));
                w.PutPoint3(point);
                WriteEditableItemData(w, data);
            });
        }

        public static void RecieveChangeEditableItemData(Package p, Project project)
        {
            var r = p.Reader;
            byte flags = r.GetByte();
            bool isId = (flags & 1) != 0;
            bool isMemoryBank = (flags & (1 << 1)) != 0;
            if (isId)
            {
                int id = r.GetUShort();
                Log.Information($"recieve editable item: {id}");
                if (isMemoryBank)
                {
                    var data = (MemoryBankData)ReadEditableItemData(r, EditableItemType.MemoryBank);
                    project.FindSubsystem<SubsystemMemoryBankBlockBehavior>().m_itemsData[id] = data;
                }
                else
                {
                    var data = (TruthTableData)ReadEditableItemData(r, EditableItemType.TruthTable);
                    project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>().m_itemsData[id] = data;
                }
            }
            else
            {
                Point3 point = r.GetPoint3();
                if (isMemoryBank)
                {
                    var data = (MemoryBankData)ReadEditableItemData(r, EditableItemType.MemoryBank);
                    project.FindSubsystem<SubsystemMemoryBankBlockBehavior>().SetBlockData(point, data);
                }
                else
                {
                    var data = (TruthTableData)ReadEditableItemData(r, EditableItemType.TruthTable);
                    project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>().SetBlockData(point, data);
                }
            }
        }

        public static void PerformEditItem(Project project, EditableItemType editableItemType, object extraData, object itemData)
        {
            IInventory inventory = null;
            int slotIndex = 0;
            CellFace cellFace = default;
            bool isEditAsItem = extraData is ValueTuple<int, IInventory>;
            if (isEditAsItem)
            {
                (slotIndex, inventory) = (ValueTuple<int, IInventory>)extraData;
            }
            else
            {
                cellFace = (CellFace)extraData;
            }
            switch (editableItemType)
            {
                case EditableItemType.MemoryBank:
                    {
                        var data = (MemoryBankData)itemData;
                        if (isEditAsItem)
                        {
                            int id = project.FindSubsystem<SubsystemMemoryBankBlockBehavior>().StoreItemDataAtUniqueId(data);
                            SendChangeEditableItemData(id, data);
                            ReplaceDataAtSlot(inventory, slotIndex, d => id);
                        }
                        else
                        {
                            project.FindSubsystem<SubsystemMemoryBankBlockBehavior>().SetBlockData(cellFace.Point, data);
                            SendChangeEditableItemData(cellFace.Point, data);
                        }
                        break;
                    }
                case EditableItemType.TruthTable:
                    {
                        var data = (TruthTableData)itemData;
                        if (isEditAsItem)
                        {
                            int id = project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>().StoreItemDataAtUniqueId(data);
                            SendChangeEditableItemData(id, data);
                            ReplaceDataAtSlot(inventory, slotIndex, d => id);
                        }
                        else
                        {
                            project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>().SetBlockData(cellFace.Point, data);
                            SendChangeEditableItemData(cellFace.Point, data);
                        }
                        break;
                    }
                case EditableItemType.AdjustableDelayGate:
                    {
                        int delay = (byte)itemData;
                        if (isEditAsItem)
                        {
                            ReplaceDataAtSlot(inventory, slotIndex, d => AdjustableDelayGateBlock.SetDelay(d, delay));
                        }
                        else
                        {
                            SubsystemTerrain st = project.FindSubsystem<SubsystemTerrain>();
                            int value = st.Terrain.GetCellValue(cellFace.X, cellFace.Y, cellFace.Z);
                            int newValue = Terrain.ReplaceData(value, AdjustableDelayGateBlock.SetDelay(Terrain.ExtractData(value), delay));
                            st.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, newValue);
                        }
                        break;
                    }
                case EditableItemType.Battery:
                    {
                        int voltage = (byte)itemData;
                        if (isEditAsItem)
                        {
                            ReplaceDataAtSlot(inventory, slotIndex, d => BatteryBlock.SetVoltageLevel(d, voltage));
                        }
                        else
                        {
                            SubsystemTerrain st = project.FindSubsystem<SubsystemTerrain>();
                            int value = st.Terrain.GetCellValue(cellFace.X, cellFace.Y, cellFace.Z);
                            int newValue = Terrain.ReplaceData(value, BatteryBlock.SetVoltageLevel(Terrain.ExtractData(value), voltage));
                            st.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, newValue);
                        }
                        break;
                    }
                case EditableItemType.Piston:
                    {
                        int newData = (int)itemData;
                        if (isEditAsItem)
                        {
                            ReplaceDataAtSlot(inventory, slotIndex, d => newData);
                        }
                        else
                        {
                            SubsystemTerrain st = project.FindSubsystem<SubsystemTerrain>();
                            int value = st.Terrain.GetCellValue(cellFace.X, cellFace.Y, cellFace.Z);
                            int newValue = Terrain.ReplaceData(value, newData);
                            st.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, newValue);
                        }
                        break;
                    }
                default:
                    return;
            }
            if (!isEditAsItem)
            {
                UpdateElectricGate(project, cellFace);
                SendUpdateElectricBlock(cellFace);
            }
        }

        public static void RecieveEditItemRequest(Package package, string guid, Project project)
        {
            var r = package.Reader;
            byte flag = r.GetByte();
            EditableItemType editableItemType = (EditableItemType)(flag & 127);
            bool isEditAsItem = (flag & 128) != 0;
            int slotIndex = 0;
            CellFace cellFace = default;
            var inventory = ProjectNet.subsystemPlayers.ComponentPlayers.FirstOrDefault(p => p.Guid == guid)?.ComponentMiner.Inventory;

            if (isEditAsItem)
            {
                slotIndex = r.GetInt();
                PerformEditItem(project, editableItemType, (slotIndex, inventory), GetEditItemData(r, editableItemType));
            }
            else
            {
                cellFace = r.GetCellFace();
                PerformEditItem(project, editableItemType, cellFace, GetEditItemData(r, editableItemType));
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
