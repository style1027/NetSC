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

namespace Game.NetWork
{
    public static class CommonLib
    {
        public const int DISCONNECT_TIMEOUT = 3000;



        public static NetWorkServer NetWorkServer = new NetWorkServer();
        public static NetWorkClient NetWorkClient = new NetWorkClient();

        public static bool ReadyToPlay = false;

        public static Texture2D BlockTexture;

        public static WorkType WorkType_
        {
            get
            {
                if (NetWorkServer.WorkStatus==WorkStatus.On) return WorkType.Server;
                else if (NetWorkClient.WorkStatus==WorkStatus.On) return WorkType.Client;
                else return WorkType.Local;
            }

        }


        public static DeliveryMethod GetDeliveryMethod(PackageFlag flag)
        {
            switch (flag)
            {
                case PackageFlag.ComponentBody:
                case PackageFlag.PlayerInput:
                    return DeliveryMethod.Unreliable;
                case PackageFlag.PlayerDig:
                    return DeliveryMethod.Sequenced;
                case PackageFlag.TerrainChunk:
                case PackageFlag.RequestPickableRemove:
                    return DeliveryMethod.ReliableUnordered;
                case PackageFlag.Pickable:
                case PackageFlag.PickableRemove:
                default:
                    return DeliveryMethod.ReliableOrdered;
            }
        }

        public static string GetStackTraceModelName()
        {
            //当前堆栈信息
            System.Diagnostics.StackTrace st = new System.Diagnostics.StackTrace();
            System.Diagnostics.StackFrame[] sfs = st.GetFrames();
            //过虑的方法名称,以下方法将不会出现在返回的方法调用列表中
            string _fullName = string.Empty;
            string _methodName = string.Empty;
            for (int i = 1; i < sfs.Length; ++i)
            {
                //非用户代码,系统方法及后面的都是系统调用，不获取用户代码调用结束
                if (System.Diagnostics.StackFrame.OFFSET_UNKNOWN == sfs[i].GetILOffset()) break;
                _methodName = sfs[i].GetMethod().Name;
                _fullName = sfs[i].GetMethod().DeclaringType.Name + "." + _methodName + "()->" + _fullName;
            }
            return _fullName.TrimEnd('-', '>');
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






        /// <summary>
        /// 获取时间戳，单位0.1ms
        /// </summary>
        /// <returns></returns>
        public static long GetMicroSeconds()
        {
            return DateTime.Now.Ticks / 10000;
        }


        //发生操作数据包
        public static void SendOpratePackage(byte[] data, PackageFlag flag, DeliveryMethod? method = null)
        {
            if (NetWorkClient.WorkStatus==WorkStatus.On)
            {
                Package package = NetWorkClient.MakePackage(flag, data);
                NetWorkClient.SendPackage(package, method);
            }
            else if (NetWorkServer.WorkStatus==WorkStatus.On)
            {
                Package package = NetWorkServer.MakePackage(flag, data);
                NetWorkServer.BroadcastPackage(package, false, false, method);
            }

        }
 

        public static byte[] SerializeEditableItem(EditableItemType editableItemType, bool isEditAsItem, int slotIndex, int id, CellFace cellFace, object obj, string guid)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write((byte)editableItemType);
            binaryWriter.Write(isEditAsItem);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(id);
            binaryWriter.Write(guid);
            WriteCellFace(binaryWriter, cellFace);
            switch (editableItemType)
            {
                case EditableItemType.MemoryBank:
                    {
                        MemoryBankData memoryBankData = (MemoryBankData)obj;
                        binaryWriter.Write(memoryBankData.Data.Count);
                        binaryWriter.Write(memoryBankData.Data.Array);
                        break;
                    }
                case EditableItemType.AdjustableDelayGate:
                    {
                        int delay = (int)obj;
                        binaryWriter.Write(delay);
                        break;
                    }
                case EditableItemType.Battery:
                    {
                        int delay = (int)obj;
                        binaryWriter.Write(delay);
                        break;
                    }
                case EditableItemType.Piston:
                    {
                        int delay = (int)obj;
                        binaryWriter.Write(delay);
                        break;
                    }
                case EditableItemType.TruthTable:
                    {
                        TruthTableData truthTableData = (TruthTableData)obj;
                        binaryWriter.Write(truthTableData.Data.Length);
                        binaryWriter.Write(truthTableData.Data);
                        break;
                    }
                default: break;
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeEditableItem(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            EditableItemType editableItemType = (EditableItemType)binaryReader.ReadByte();
            bool isEditAsItem = binaryReader.ReadBoolean();
            int slotIndex = binaryReader.ReadInt32();
            int ID = binaryReader.ReadInt32();
            string guid = binaryReader.ReadString();
            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == guid).FirstOrDefault();
            IInventory inventory = playerData.ComponentPlayer.ComponentMiner.Inventory;
            CellFace cellFace = ReadCellFace(binaryReader);
            switch (editableItemType)
            {
                case EditableItemType.MemoryBank:
                    {
                        MemoryBankData memoryBankData = new MemoryBankData();
                        int readLen = binaryReader.ReadInt32();
                        byte[] mdata = binaryReader.ReadBytes(readLen);
                        for (int i = 0; i < readLen; i++) memoryBankData.Write(i, mdata[i]);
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
                        TruthTableData truthTableData = new TruthTableData();
                        int readLen = binaryReader.ReadInt32();
                        byte[] mdata = binaryReader.ReadBytes(readLen);
                        for (int i = 0; i < readLen; i++) truthTableData.Data = mdata;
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


        public static byte[] SerializeMakeLightningStrike(Vector3 hitDirection)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteVector3(binaryWriter, hitDirection);
            return memoryStream.ToArray();
        }
        public static void DeSerializeMakeLightningStrike(byte[] data, SubsystemSky subsystemsky)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            subsystemsky.NetMakeLightingStrike(ReadVector3(binaryReader));
        }

        public static byte[] SerializeSpawnEntity(int CreatureID, SpawnEntityData data, Quaternion rotation)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(CreatureID);
            binaryWriter.Write(data.ConstantSpawn);
            binaryWriter.Write(data.TemplateName);
            WriteVector3(binaryWriter, data.Position);
            WriteQuaternion(binaryWriter, rotation);
            return memoryStream.ToArray();
        }
        public static byte[] DeSerializeSpawnEntity(byte[] data, SubsystemSpawn subsystemSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int cid = binaryReader.ReadInt32();
            SpawnEntityData spawnEntityData = new SpawnEntityData() { ConstantSpawn = binaryReader.ReadBoolean(), TemplateName = binaryReader.ReadString(), Position = ReadVector3(binaryReader) };
            ProjectNet.subsystemCreatureSpawn.CreateEntityLogic(spawnEntityData, null, null, out ComponentFrame componentFrame);
            componentFrame.CreatetureID = cid;
            return memoryStream.ToArray();
        }
        public static byte[] SerializeDeSpawnEntity(List<ComponentSpawn> cids)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(cids.Count);
            for (int i=0;i<cids.Count;i++) {
                binaryWriter.Write(cids[i].ComponentCreature.ComponentBody.CreatetureID);
            }
            return memoryStream.ToArray();
        }
        public static byte[] DeSerializeDeSpawnEntity(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int len = binaryReader.ReadInt32();
            for (int i=0;i<len;i++) {
                int cid = binaryReader.ReadInt32();
                ProjectNet.subsystemSpawn.NetDespawn(cid);
            }
            return memoryStream.ToArray();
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

        public static byte[] SerializeDispenser(Point3 point, int face, int value, DispenserBlock.Mode mod)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WritePoint3(binaryWriter, point);
            binaryWriter.Write(face);
            binaryWriter.Write(value);
            binaryWriter.Write((byte)mod);
            return memoryStream.ToArray();
        }

        public static void DeSerializeDispenser(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Point3 point = ReadPoint3(binaryReader);
            int face = binaryReader.ReadInt32();
            int value = binaryReader.ReadInt32();
            DispenserBlock.Mode mode = (DispenserBlock.Mode)binaryReader.ReadByte();
            ComponentBlockEntity blockEntity = ProjectNet.subsystemBlockEntities.GetBlockEntity(point.X, point.Y, point.Z);
            if (blockEntity != null)
            {
                ComponentDispenser dispenser = blockEntity.Entity.FindComponent<ComponentDispenser>();
                dispenser.DispenseItem(point, face, value, mode);
            }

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
        public static byte[] SerializeHello()
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            int AllFileCount = ModsManager.quickAddModsFileList.Count;
            binaryWriter.Write(ProjectNet.Server_Version);//服务器版本
            binaryWriter.Write(AllFileCount);//Mod数量
            foreach (FileEntry fileEntry in ModsManager.quickAddModsFileList)
            {
                binaryWriter.Write(fileEntry.Filename);//每个Mod文件
            }
            return memoryStream.ToArray();
        }

        public static void DeSerializeHello(Package p, Client con)
        {
            MemoryStream memoryStream = new MemoryStream(p.Data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int AllFileCount = ModsManager.quickAddModsFileList.Count;
            string checkVer = binaryReader.ReadString();
            int AllCount = binaryReader.ReadInt32();
            string msg = ""; string clienmodList = "";
            for (int i = 0; i < AllCount; i++)
            {
                string name = binaryReader.ReadString();
                bool check1 = ModsManager.quickAddModsFileList.Where(pa => pa.Filename == name).FirstOrDefault() != null;
                clienmodList += name + "\n";
                if (!check1)
                {
                    msg = "false";
                }
            }
            string modlist = "";
            foreach (FileEntry fileEntry in ModsManager.quickAddModsFileList)
            {
                modlist += fileEntry.Filename;//每个Mod文件
                modlist += "\n";
            }
            byte[] data = null;
            con.GUID = p.Guid;
            bool allow = true;
            if (checkVer != ProjectNet.Server_Version)
            {
                data = CommonLib.SerializeString("服务器与客户端版本不一致，连接失败");
                allow = false;
            }
            foreach (PlayerData playerData in ProjectNet.subsystemPlayers.PlayersData)
            {
                if (playerData.PlayerGUID == p.Guid)
                {
                    string reason = "服务器已存在和你相同ID的玩家，请先退出游戏断开连接后重试";
                    var client = NetWorkServer.Clients.FirstOrDefault(c => c.ID != p.FromClientID && c.GUID == p.Guid);
                    if (client != null)
                    {
                        if (!NetWorkServer.IsConnected(client) && Time.RealTime - client.lastRecived > 1.5f)
                        {
                            NetWorkServer.RemoveClient(client);
                            reason = "服务器存在和你相同ID的幽灵玩家，已经尝试移除；请等待一会后重试";
                        }
                    }
                    else
                    {
                        ProjectNet.subsystemPlayers.MakePlayerOffline(playerData);
                        break;
                    }
                    data = SerializeString(reason);
                    allow = false;
                    break;
                }
            }
            if (AllFileCount != AllCount || !string.IsNullOrEmpty(msg))
            {
                if (string.IsNullOrEmpty(modlist)) modlist = "\n[无]";
                if (string.IsNullOrEmpty(clienmodList)) clienmodList = "\n[无]";
                data = CommonLib.SerializeString("服务器安装Mod与客户端安装Mod不一致\n服务器安装Mod列表\n" + modlist + "客户端安装Mod列表\n" + clienmodList);
                allow = false;
            }
            if (allow)
            {
                data = CommonLib.Compress(System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(ProjectNet.project)));
            }
            //PlayerData playerData2 = ProjectNet.subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault();
            Package package1 = NetWorkServer.MakePackage(PackageFlag.Hello, data);
            NetWorkServer.SendPackage(package1, con);

        }

        public static byte[] SerializeAttackBody(int toID, int FromID, Vector3 hitPoint, Vector3 hitDirection, float attackPower, bool isMeleeAttack, bool IsMiss)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            int flags = 0;
            flags |= IsMiss ? 1 : 0;
            flags |= isMeleeAttack ? 2 : 0;
            binaryWriter.Write((byte) flags);
            binaryWriter.Write(toID);
            binaryWriter.Write(FromID);
            WriteVector3(binaryWriter, hitPoint);
            WriteVector3(binaryWriter, hitDirection);
            binaryWriter.Write(attackPower);
            return memoryStream.ToArray();
        }
        public static void DeSerializeAttackBody(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            byte flags = binaryReader.ReadByte();
            bool IsMiss = (flags & 1) != 0;
            int toID = binaryReader.ReadInt32();
            int FromID = binaryReader.ReadInt32();
            Vector3 hitPoint = ReadVector3(binaryReader);
            Vector3 hitDirection = ReadVector3(binaryReader);
            float attackPower = binaryReader.ReadSingle();
            bool isMeleeAttack = (flags & 2) != 0;
            ComponentCreature componentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(FromID);
            ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
            if (!IsMiss)
            {
                if (componentBody != null) {
                    HitValueParticleSystem particleSystem = new HitValueParticleSystem(hitPoint + 0.75f * hitDirection, 1f * hitDirection + componentBody.Velocity, Color.White, (0f - attackPower).ToString("0", CultureInfo.InvariantCulture));
                    ProjectNet.subsystemParticles.AddParticleSystem(particleSystem);
                    ProjectNet.subsystemAudio.PlayRandomSound("Audio/Impacts/Body", 1f, new Random().Float(-0.3f, 0.3f), componentBody.Position, 4f, autoDelay: false);
                }
            }
            else
            {//未命中
                HitValueParticleSystem particleSystem = new HitValueParticleSystem(hitPoint + 0.75f * hitDirection, 1f * hitDirection + componentCreature.ComponentBody.Velocity, Color.White, LanguageControl.Get(ComponentMiner.fName, 2));
                ProjectNet.subsystemParticles.AddParticleSystem(particleSystem);
            }
        }
        public static byte[] SerializeSetOnFire(int toID, Point3 point, float duration)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(toID);
            WritePoint3(binaryWriter, point);
            binaryWriter.Write(duration);
            return memoryStream.ToArray();
        }
        public static void DeSerializeSetOnFire(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int toID = binaryReader.ReadInt32();
            Point3 point = ReadPoint3(binaryReader);
            float duration = binaryReader.ReadSingle();
            if (toID == 0)
            {
                ProjectNet.project.FindSubsystem<SubsystemFireBlockBehavior>().SetCellOnFire(point.X, point.Y, point.Z, duration);

            }
            else
            {
                ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
                if (componentBody != null)
                {
                    ComponentOnFire componentOnFire = componentBody.Entity.FindComponent<ComponentOnFire>();
                    if (componentOnFire != null) componentOnFire.SetOnFire(null, duration);
                }
            }
        }
        public static byte[] SerializeTexture2D()
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            bool needAsync = !string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.BlocksTextureName);
            binaryWriter.Write(needAsync);
            if (needAsync)
            {
                using (Stream stream = Storage.OpenFile(BlocksTexturesManager.GetFileName(ProjectNet.subsystemGameInfo.WorldSettings.BlocksTextureName), OpenFileMode.Read))
                {
                    stream.Position = 0L;
                    binaryWriter.Write(stream.Length);
                    binaryWriter.Write(ModsManager.StreamToBytes(stream));
                }
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeTexture2D(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool hasText = binaryReader.ReadBoolean();
            if (hasText)
            {
                MemoryStream memoryStream1 = new MemoryStream(binaryReader.ReadBytes((int)binaryReader.ReadInt64()));
                BlockTexture = Texture2D.Load(memoryStream1);
            }
        }
        public static void WriteColor(BinaryWriter binaryWriter, Color color)
        {
            binaryWriter.Write(color.R);
            binaryWriter.Write(color.G);
            binaryWriter.Write(color.B);
            binaryWriter.Write(color.A);
        }
        public static Color ReadColor(BinaryReader binaryReader)
        {
            return new Color(binaryReader.ReadByte(), binaryReader.ReadByte(), binaryReader.ReadByte(), binaryReader.ReadByte());
        }




        public static byte[] SerializeBlockEntity(string Name, Point3 point, bool HasInventory, int InventoryID)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(Name);
            WritePoint3(binaryWriter, point);
            if (HasInventory)
            {
                binaryWriter.Write(HasInventory);
                binaryWriter.Write(InventoryID);
            }
            else
            {
                binaryWriter.Write(HasInventory);
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeBlockEntity(byte[] data)
        {
            //MemoryStream memoryStream = new MemoryStream(data);
            //BinaryReader binaryReader = new BinaryReader(memoryStream);
            //string name = binaryReader.ReadString();
            //Point3 point = ReadPoint3(binaryReader);
            //ProjectNet.subsystemBlockEntities.CreateBlockEntityLogic(name, point);
            //int cid = 0;
            //if (binaryReader.ReadBoolean())
            //{
            //    inventoryBase.InventoryId = cid = binaryReader.ReadInt32();
            //}
        }


    }
}
