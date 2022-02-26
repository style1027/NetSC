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
#if DEBUG
        public const int DISCONNECT_TIMEOUT = 900000;
#else
        public const int DISCONNECT_TIMEOUT = 5000;
#endif

        public static NetNode Net = new NetNode();

        public static bool ReadyToPlay = false;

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
                UserId = new Guid(IsOfflineMode ? SettingsManager.OfflineToken : SettingsManager.ScpboxAccessToken);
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
            WorkType = WorkType.Server;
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
                    w.Put((byte)SubsystemPlayers.MaxPlayers);
                    w.Put((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
                    w.Put(!string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.Password));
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
                    w.Put((byte)SubsystemPlayers.MaxPlayers);
                    w.Put((byte)ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
                    w.Put(!string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.Password));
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
            xElement.Element("Entities").Remove();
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
            byte[] data = null;
            using (var outStream = new MemoryStream())
            {
                using (var zipStream = new GZipStream(outStream, CompressionLevel.Optimal, true))
                {
                    zipStream.Write(datas, 0, datas.Length);
                }
                data = outStream.ToArray();
            }
            return data;
        }
        
        public static Stream StreamDecompress(Stream input)
        {
            MemoryStream memoryStream = new MemoryStream();
            Stream stream = new GZipStream(input, CompressionMode.Decompress);
            stream.CopyTo(memoryStream);
            memoryStream.Position = 0L;
            return memoryStream;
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

		/// <summary>
		/// 获取时间戳，单位0.1ms
		/// </summary>
		/// <returns></returns>
		public static long GetMicroSeconds() => DateTime.Now.Ticks / 10000;

#if CHUNK_TIMER
		static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
#endif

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
                        var truthTableData = new TruthTableData();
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
        public static void GetStackTrace()
        {
            System.Diagnostics.StackTrace st = new System.Diagnostics.StackTrace();
            System.Diagnostics.StackFrame[] sfs = st.GetFrames();
            string _filterdName = "ResponseWrite,ResponseWriteError,";
            string _fullName = string.Empty, _methodName = string.Empty;
            for (int i = 1; i < sfs.Length; ++i)
            {
                if (System.Diagnostics.StackFrame.OFFSET_UNKNOWN == sfs[i].GetILOffset()) break;
                _methodName = sfs[i].GetMethod().Name;//方法名称
                if (_filterdName.Contains(_methodName)) continue;
                Type type = sfs[i].GetMethod().ReflectedType;
                Console.WriteLine(type.FullName + "." + _methodName + "()->" + _fullName);
            }
            st = null;
            sfs = null;
            _filterdName = _methodName = null;
        }
        public static void RecieveEditItemRequest(Package package, Guid guid, Project project)
        {
            var r = package.Reader;
            byte flag = r.GetByte();
            var editableItemType = (EditableItemType)(flag & 127);
            bool isEditAsItem = (flag & 128) != 0;
            int slotIndex = 0;
            CellFace cellFace = default;
            var inventory = ProjectNet.subsystemPlayers.ComponentPlayers.FirstOrDefault(p => p.PlayerData.PlayerGUID == guid)?.ComponentMiner.Inventory;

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

        public static void DeSerializeSetPlayerData(byte[] data, Guid PlayerGuid)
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
