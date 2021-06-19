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

        public static int MType
        {
            get
            {
                if (Net.IsServer) return 1;
                else if (Net.CurrentStage == NetNode.Stage.Connected) return 2;
                else return 0;
            }

        }

        public enum EditableItemType : byte
        {
            MemoryBank, TruthTable, AdjustableDelayGate,
            Battery, Piston
        }

        public enum PackageFlag : byte
        {
            Hello, HelloReply, GetPlayer, PlayerInput, PlayerDig, Place, InventoryAdd, InventoryRemove, ProcessSlotItems,
            Pickable, PickableRemove, PlayerMsg, PlayerMsgList, ComponentBody, PlayerUse, PlayerHit, SpawnEntity, DeSpawnEntity,
            SubsystemGrass, SubsystemPlantUpdate, SubsystemPlantOnPoll, PlayerAim, MakeLightningStrike, ServerInfo, PlayerQuit, Injure,
            EditableItem, StartFlu, Sneeze, FluEffect, Dispenser, SetPlayerData, Sleep, AttackBody, SetOnFire, GetBlockTexture, SignData, SetOwnChunk,
            FurnitureDesign, ComponentMount, TerrainChunk, Explode, BlockEntity, AcquireItems, DispenserModeChange, PlayerInteract,
            PlayerRestart, RequestPickableRemove, DragDrop, RequestPlayerEntity, RequestBodyEntity, RequestEntityResponse,
            ClientJoin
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

        public static DeliveryMethod GetDeliveryMethod(PackageFlagN flag)
        {
            switch (flag)
            {
                case PackageFlagN.ChangeBody:
                case PackageFlagN.PlayerInput:
                    return DeliveryMethod.Unreliable;
                case PackageFlagN.ChangeCell:
                    return DeliveryMethod.Sequenced;
                case PackageFlagN.ChunkReply:
                case PackageFlagN.RemovePickableRequest:
                case PackageFlagN.ChangeCellRequest:
                case PackageFlagN.ChangeEditableRequest:
                case PackageFlagN.ChangeInventoryRequest:
                    return DeliveryMethod.ReliableUnordered;
                case PackageFlagN.AddPickable:
                case PackageFlagN.RemovePickable:
                default:
                    return DeliveryMethod.ReliableOrdered;
            }
        }

        public static void ReplyServerInfo(IPEndPoint ep, Package p)
        {
            if (p.Flag == PackageFlagN.ServerInfoRequest)
            {
                Net.netManager.SendUnconnectedMessage(Net.MakePackage(PackageFlagN.ServerInfoReply, SerializeServerInfo()).Serialize(), ep);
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

        public static string GetNowProject(Project project)
        {
            XElement xElement = new XElement("Project");
            project.Save().Save(xElement);
            return xElement.ToString();
        }
        public static void WriteVector3(BinaryWriter binaryWriter, Vector3 vector)
        {
            binaryWriter.Write(vector.X);
            binaryWriter.Write(vector.Y);
            binaryWriter.Write(vector.Z);
        }
        public static Vector3 ReadVector3(BinaryReader binaryReader)
        {
            Vector3 vector = Vector3.Zero;
            vector.X = binaryReader.ReadSingle();
            vector.Y = binaryReader.ReadSingle();
            vector.Z = binaryReader.ReadSingle();
            return vector;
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
        public static void WriteSmallFloat(BinaryWriter binaryWriter, float f)
        {
            binaryWriter.Write((short)(f * 32768f));
        }
        public static float ReadSmallFloat(BinaryReader binaryReader)
        {
            return binaryReader.ReadInt16() / 32768f;
        }
        public static void WriteNormalizedVector2(BinaryWriter binaryWriter, Vector2 vector)
        {
            //WriteSmallFloat(binaryWriter, vector.X);
            //WriteSmallFloat(binaryWriter, vector.Y);
            WriteVector2(binaryWriter, vector);
        }
        public static Vector2 ReadNormalizedVector2(BinaryReader binaryReader)
        {
            //return new Vector2(ReadSmallFloat(binaryReader), ReadSmallFloat(binaryReader));
            return ReadVector2(binaryReader);
        }
        public static void WriteNormalizedVector3(BinaryWriter binaryWriter, Vector3 vector)
        {
            //WriteSmallFloat(binaryWriter, vector.X);
            //WriteSmallFloat(binaryWriter, vector.Y);
            //WriteSmallFloat(binaryWriter, vector.Z);
            WriteVector3(binaryWriter, vector);
        }
        public static Vector3 ReadNormalizedVector3(BinaryReader binaryReader)
        {
            //return new Vector3(ReadSmallFloat(binaryReader), ReadSmallFloat(binaryReader), ReadSmallFloat(binaryReader));
            return ReadVector3(binaryReader);
        }
        public static void WriteVector2(BinaryWriter binaryWriter, Vector2 vector)
        {
            binaryWriter.Write(vector.X);
            binaryWriter.Write(vector.Y);
        }
        public static Vector2 ReadVector2(BinaryReader binaryReader)
        {
            Vector2 vector = Vector2.Zero;
            vector.X = binaryReader.ReadSingle();
            vector.Y = binaryReader.ReadSingle();
            return vector;
        }
        public static void WritePoint2(BinaryWriter binaryWriter, Point2 point)
        {
            binaryWriter.Write(point.X);
            binaryWriter.Write(point.Y);
        }
        public static Point2 ReadPoint2(BinaryReader binaryReader)
        {
            Point2 point = Point2.Zero;
            point.X = binaryReader.ReadInt32();
            point.Y = binaryReader.ReadInt32();
            return point;
        }
        public static void WritePoint3(BinaryWriter binaryWriter, Point3 point)
        {
            binaryWriter.Write(point.X);
            binaryWriter.Write(point.Y);
            binaryWriter.Write(point.Z);
        }

        public static Point3 ReadPoint3(BinaryReader binaryReader)
        {
            Point3 point = Point3.Zero;
            point.X = binaryReader.ReadInt32();
            point.Y = binaryReader.ReadInt32();
            point.Z = binaryReader.ReadInt32();
            return point;
        }
        public static void WriteQuaternion(BinaryWriter binaryWriter, Quaternion quaternion)
        {
            if (quaternion.W > 0)
            {
                WriteSmallFloat(binaryWriter, quaternion.X);
                WriteSmallFloat(binaryWriter, quaternion.Y);
                WriteSmallFloat(binaryWriter, quaternion.Z);
            }
            else
            {
                WriteSmallFloat(binaryWriter, quaternion.X);
                WriteSmallFloat(binaryWriter, quaternion.Y);
                WriteSmallFloat(binaryWriter, quaternion.Z);
            }
        }
        public static Quaternion ReadQuaternion(BinaryReader binaryReader)
        {
            float x = ReadSmallFloat(binaryReader);
            float y = ReadSmallFloat(binaryReader);
            float z = ReadSmallFloat(binaryReader);
            return new Quaternion(x, y, z, MathUtils.Sqrt(1 - x * x - y * y - z * z));
        }
        public static void WriteRay3(BinaryWriter binaryWriter, Ray3 ray3)
        {
            WriteVector3(binaryWriter, ray3.Position);
            WriteNormalizedVector3(binaryWriter, ray3.Direction);
        }
        public static Ray3 ReadRay3(BinaryReader binaryReader)
        {
            return new Ray3(ReadVector3(binaryReader), ReadNormalizedVector3(binaryReader));
        }
        public static void WriteCellFace(BinaryWriter binaryWriter, CellFace cellFace)
        {
            binaryWriter.Write(cellFace.X);
            binaryWriter.Write(cellFace.Y);
            binaryWriter.Write(cellFace.Z);
            binaryWriter.Write((byte)cellFace.Face);
        }
        public static CellFace ReadCellFace(BinaryReader binaryReader)
        {
            return new CellFace(binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadByte());
        }
        public static void WriteTerrainRayCast(BinaryWriter binaryWriter, TerrainRaycastResult terrainRaycastResult)
        {
            WriteCellFace(binaryWriter, terrainRaycastResult.CellFace);
            WriteRay3(binaryWriter, terrainRaycastResult.Ray);
            binaryWriter.Write(terrainRaycastResult.CollisionBoxIndex);
            binaryWriter.Write(terrainRaycastResult.Distance);
            binaryWriter.Write(terrainRaycastResult.Value);
        }
        public static TerrainRaycastResult ReadTerrainRayCast(BinaryReader binaryReader)
        {
            return new TerrainRaycastResult() { 
                CellFace = ReadCellFace(binaryReader), 
                Ray = ReadRay3(binaryReader), 
                CollisionBoxIndex = binaryReader.ReadInt32(), 
                Distance = binaryReader.ReadSingle(), 
                Value = binaryReader.ReadInt32() 
            };
        }
        public static void WriteBlockPlaceMentData(BinaryWriter binaryWriter, BlockPlacementData blockPlacementData)
        {
            WriteCellFace(binaryWriter, blockPlacementData.CellFace);
            binaryWriter.Write(blockPlacementData.Value);
        }
        public static BlockPlacementData ReadBlockPlaceMentData(BinaryReader binaryReader)
        {
            return new BlockPlacementData() { CellFace = ReadCellFace(binaryReader), Value = binaryReader.ReadInt32() };
        }
        public static byte[] SerializePlayerInput(ComponentPlayer player)
        {
            int flags = 0;
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);

            flags |= MType == 1 ? 1 : 0;
            flags |= player.ComponentBody.ParentBody != null ? 2 : 0;
            flags |= player.ComponentLocomotion.WalkOrder.HasValue ? 4 : 0;
            flags |= player.ComponentLocomotion.IsCreativeFlyEnabled ? 8 : 0;
            flags |= player.ComponentInput.PlayerInput.Drop ? 16 : 0;
            flags |= player.ComponentInput.PlayerInput.Dig.HasValue ? 32 : 0;
            binaryWriter.Write((byte)flags);
            //数据包头固定37字节
            if (MType == 1)
            {
                binaryWriter.Write(ProjectNet.subsystemTimeOfDay.TimeOfDayOffset);
            }
            binaryWriter.Write(player.ComponentBody.CreatetureID);
            if (player.ComponentBody.ParentBody != null)
            {
                WriteVector3(binaryWriter, player.ComponentBody.ParentBody.Position);
                WriteQuaternion(binaryWriter, player.ComponentBody.Rotation);
                WriteVector3(binaryWriter, player.ComponentBody.ParentBody.Velocity);
            }
            else
            {
                WriteVector3(binaryWriter, player.ComponentBody.Position);//12字节
                WriteQuaternion(binaryWriter, player.ComponentBody.Rotation);//12字节
                WriteVector3(binaryWriter, player.ComponentBody.Velocity);//12字节
            }
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookAngles);//8字节
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookOrder);//8字节

            //binaryWriter.Write(player.ComponentLocomotion.WalkOrder.HasValue);//1字节
            if (player.ComponentLocomotion.WalkOrder.HasValue)
                WriteVector2(binaryWriter, player.ComponentLocomotion.WalkOrder.Value);//8字节
            binaryWriter.Write(player.ComponentLocomotion.WalkSpeed);//4字节

            WriteVector2(binaryWriter, player.ComponentLocomotion.TurnOrder);//8字节
            //binaryWriter.Write(player.ComponentHealth.Health);
            binaryWriter.Write((byte)player.ComponentMiner.Inventory.ActiveSlotIndex);//1字节
            //binaryWriter.Write(player.ComponentInput.PlayerInput.Dig.HasValue);//1字节
            binaryWriter.Write(player.ComponentVitalStats.Temperature);//4字节
            binaryWriter.Write(player.ComponentVitalStats.Stamina);//4字节
            binaryWriter.Write(player.ComponentVitalStats.Sleep);//4字节
            binaryWriter.Write(player.ComponentVitalStats.Wetness);//4字节
            binaryWriter.Write(player.ComponentVitalStats.Food);//4字节

            return memoryStream.ToArray();
        }
        public static void DeSerializePlayerInput(byte[] data, SubsystemTimeOfDay subsystemTimeOfDay)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            byte flags = binaryReader.ReadByte();
            if ((flags & 1) != 0)
            {
                subsystemTimeOfDay.TimeOfDayOffset = binaryReader.ReadDouble();
            }
            int CreatureID = binaryReader.ReadInt32();
            ComponentPlayer player = ProjectNet.subsystemPlayers.ComponentPlayers.Where(p => p.ComponentBody.CreatetureID == CreatureID).FirstOrDefault();
            if (player == null) return;//防止主机死亡报错
            if ((flags & 2) != 0)
            {//骑乘状态
                if (player.ComponentBody.ParentBody != null)
                {
                    player.ComponentBody.ParentBody.netPosition.Value = ReadVector3(binaryReader);
                    player.ComponentBody.ParentBody.netRotation.Value = ReadQuaternion(binaryReader);
                    player.ComponentBody.ParentBody.Velocity = ReadVector3(binaryReader);
                }
                else
                {
                    ReadVector3(binaryReader);
                    ReadQuaternion(binaryReader);
                    ReadVector3(binaryReader);
                    player.ComponentRider.StartNetDismounting();
                }
            }
            else
            {
                player.ComponentBody.netPosition.Value = ReadVector3(binaryReader);
                player.ComponentBody.netRotation.Value = ReadQuaternion(binaryReader);
                player.ComponentBody.Velocity = ReadVector3(binaryReader);
            }

            player.ComponentLocomotion.LookAngles = ReadVector2(binaryReader);
            player.ComponentLocomotion.LookOrder = ReadVector2(binaryReader);

            if ((flags & 4) != 0) player.ComponentLocomotion.WalkOrder = ReadVector2(binaryReader);
            player.ComponentLocomotion.IsCreativeFlyEnabled = (flags & 8) != 0;
            player.ComponentLocomotion.WalkSpeed = binaryReader.ReadSingle();

            player.ComponentLocomotion.TurnOrder = ReadVector2(binaryReader);
            //player.ComponentHealth.Health = binaryReader.ReadSingle();
            player.ComponentMiner.Inventory.ActiveSlotIndex = binaryReader.ReadByte();
            if ((flags & 32) == 0 && player.ComponentMiner.NetDigCellFace != null)
            {
                player.m_isDigBlocked = false;
                player.ComponentMiner.m_digProgress = 0f;
                player.ComponentMiner.NetDigProgress = 0f;
                player.ComponentMiner.NetDigCellFace = null;
                player.ComponentMiner.DigCellFace = null;
            }
            player.ComponentVitalStats.Temperature = binaryReader.ReadSingle();
            player.ComponentVitalStats.Stamina = binaryReader.ReadSingle();
            player.ComponentVitalStats.Sleep = binaryReader.ReadSingle();
            player.ComponentVitalStats.Wetness = binaryReader.ReadSingle();
            player.ComponentVitalStats.Food = binaryReader.ReadSingle();
        }
        public static byte[] SerializeEntityResponse(Entity entity)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);
            SerializeEntity(writer, entity);
            return Compress(stream);
        }
        public static void DeserializeEntityResponse(byte[] data)
        {
            using (var s = StreamDecompress(new MemoryStream(data)))
            {
                var entity = DeserializeEntity(new BinaryReader(s));
                GameManager.Project.AddEntity(entity);
            }
        }
        public static void WriteVDict(BinaryWriter writer, ValuesDictionary dict)
        {
            var elem = new XElement("Values");
            dict.Save(elem);
            writer.Write(XmlUtilities.XmlUtils.SaveXmlToString(elem, true));
        }
        public static ValuesDictionary ReadVDict(BinaryReader reader)
        {
            var dict = new ValuesDictionary();
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(reader.ReadString(), true);
            dict.ApplyOverrides(elem);
            return dict;
        }
        public static byte[] SerializePlayerData(PlayerData pd)
        {
            var mem = new MemoryStream();
            var writer = new BinaryWriter(mem);
            var vd = new ValuesDictionary();
            pd.Save(vd);
            WriteVDict(writer, vd);
            return mem.ToArray();
        }
        public static PlayerData DeseralizePlayerData(byte[] data)
        {
            using (var mem = new MemoryStream(data))
            {
                var reader = new BinaryReader(mem);
                var vd = ReadVDict(reader);
                PlayerData pd = new PlayerData(GameManager.Project);
                pd.Load(vd);
                return pd;
            }
        }
        public static void SerializeEntity(BinaryWriter writer, Entity entity)
        {
            var elem = new XElement("Values");
            var data = GameManager.Project.SaveEntities(new Entity[] { entity });
            data.EntitiesData[0].Save(elem);
            writer.Write(XmlUtilities.XmlUtils.SaveXmlToString(elem, true));
        }
        public static Entity DeserializeEntity(BinaryReader reader)
        {
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(reader.ReadString(), true);
            var data = new EntityDataList();
            data.EntitiesData = new List<EntityData>(1);
            data.EntitiesData.Add(new EntityData(DatabaseManager.GameDatabase, elem));
            return GameManager.Project.LoadEntities(data)[0];
        }
        public static void WriteTerrainChunk(BinaryWriter binaryWriter, TerrainChunk chunk)
        {
            for (int i = 0; i < 65535; i++)
            {
                binaryWriter.Write(chunk.Cells[i]);
            }
            for (int i = 0; i < 256; i++)
            {
                binaryWriter.Write(chunk.Shafts[i]);
            }
        }
        public static void ReadTerrainChunk(BinaryReader binaryReader, TerrainChunk terrainChunk)
        {
            for (int i = 0; i < 65535; i++)
            {
                terrainChunk.SetCellValueFast(i, binaryReader.ReadInt32());
            }
            for (int i = 0; i < 256; i++)
            {
                terrainChunk.Shafts[i] = binaryReader.ReadInt32();
            }
            terrainChunk.IsLoaded = true;
        }

        /// <summary>
        /// 获取时间戳，单位0.1ms
        /// </summary>
        /// <returns></returns>
        public static long GetMicroSeconds()
        {
            return DateTime.Now.Ticks / 10000;
        }

        public static byte[] SerializeTerrainChunk(TerrainChunk chunk, bool IsRequest = true)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WritePoint2(binaryWriter, chunk.Coords);
            binaryWriter.Write(IsRequest);
            if (!IsRequest) WriteTerrainChunk(binaryWriter, chunk);
            return memoryStream.ToArray();
        }

#if CHUNK_TIMER
        static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
#endif

        public static void DeSerializeTerrainChunk(byte[] data, Client client = null)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Point2 point2 = ReadPoint2(binaryReader);
            bool IsRequest = binaryReader.ReadBoolean();
            if (!IsRequest)
            {
                if (TerrainUpdater.waitUpdateFromNetChunks.TryGetValue(point2, out TerrainChunk terrainChunk))
                {
                    ReadTerrainChunk(binaryReader, terrainChunk);
                    terrainChunk.ThreadState = TerrainChunkState.InvalidLight;
                    terrainChunk.ModificationCounter = 65535;
                    ProjectNet.subsystemTerrain.TerrainSerializer.SaveChunk(terrainChunk);
                    TerrainUpdater.waitUpdateFromNetChunks.Remove(point2);
                }
            }
            else
            {
                AsyncDispatcher.Dispatch(UpdateChunk(point2, client));
            }
        }

        private static IEnumerator<bool> UpdateChunk(Point2 point2, Client client)
        {
            while (ReadyToPlay)
            {
                TerrainUpdater terrainUpdater = ProjectNet.subsystemTerrain.TerrainUpdater;
                TerrainChunk terrainChunk = ProjectNet.subsystemTerrain.Terrain.GetChunkAtCoords(point2.X, point2.Y);
                if (terrainChunk == null)
                {
                    terrainChunk = ProjectNet.subsystemTerrain.Terrain.AllocateChunk(point2.X, point2.Y);
                    terrainChunk.StartTime = GetMicroSeconds();
                    terrainUpdater.UpdateChunkSingleStep(terrainChunk, ProjectNet.subsystemSky.SkyLightValue);
                }
                else
                {
                    if (terrainChunk.ThreadState == TerrainChunkState.InvalidLight || terrainChunk.ThreadState == TerrainChunkState.Valid)
                    {
#if CHUNK_TIMER
                        chunkStopwatch.Restart();
#endif
                        Package package = Net.MakePackage(PackageFlagN.ChunkReply, Compress(SerializeTerrainChunk(terrainChunk, false)));
#if CHUNK_TIMER
                        Log.Information($"compressed chunk size: {package.Data.Length}");
#endif
                        PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == client.GUID).FirstOrDefault();
                        if (playerData != null)
                        {
                            //更新该区块
                            ProjectNet.subsystemTerrain.TerrainUpdater.SetUpdateLocation(playerData.PlayerIndex, playerData.GameWidget.ActiveCamera.ViewPosition.XZ, ProjectNet.subsystemSky.VisibilityRange, 64f);
                        }
                        Net.SendPackage(package, client);
#if CHUNK_TIMER
                        chunkStopwatch.Stop();
                        Log.Information($"Serialize chunk {chunkStopwatch.ElapsedMilliseconds} ms");
#endif
                        yield return true;
                    }
                    if (terrainChunk.ThreadState < TerrainChunkState.Valid) terrainUpdater.UpdateChunkSingleStep(terrainChunk, ProjectNet.subsystemSky.SkyLightValue);
                }
                yield return false;
            }
        }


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
        public static byte[] SerializeDragDrop(int inventoryId, int slotIndex, int count, Vector3 position, Vector3 velocity)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(inventoryId);//4
            binaryWriter.Write(slotIndex);//8
            binaryWriter.Write(count);//12
            WriteVector3(binaryWriter, position);//24
            WriteVector3(binaryWriter, velocity);//36
            return memoryStream.ToArray();
        }
        public static void DeserializeDragDrop(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int invId = binaryReader.ReadInt32();
            int slotIndex = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            var position = ReadVector3(binaryReader);
            var velocity = ReadVector3(binaryReader);
            var inventory = ProjectNet.inventories.FindInventoryById(invId);
            if (inventory != null)
            {
                int slotValue = inventory.GetSlotValue(slotIndex);
                int num = inventory.RemoveSlotItems(slotIndex, count);
                if (num > 0)
                {
                    ProjectNet.subsystemPickables.AddPickable(slotValue, num, position, velocity, null);
                }
            }
        }
        public static byte[] SerializeDig(ComponentPlayer player, TerrainRaycastResult terrainRaycastResult, bool finished = false)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(player.ComponentMiner.DigCellFace.HasValue);
            if (player.ComponentMiner.DigCellFace.HasValue) WriteCellFace(binaryWriter, player.ComponentMiner.DigCellFace.Value);
            if (!finished && player.ComponentMiner.DigProgress < 1f) binaryWriter.Write(player.ComponentMiner.DigProgress);
            else if (!finished && player.ComponentMiner.DigProgress >= 1f) binaryWriter.Write(0.99f);
            else if (finished) binaryWriter.Write(1f);
            binaryWriter.Write(player.ComponentMiner.m_lastPokingPhase);
            binaryWriter.Write(player.ComponentMiner.PokingPhase);
            WriteTerrainRayCast(binaryWriter, terrainRaycastResult);
            return memoryStream.ToArray();
        }
        public static void DeSerializeDig(byte[] data, ComponentMiner componentMiner)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            if (binaryReader.ReadBoolean())
            {
                componentMiner.NetDigCellFace = ReadCellFace(binaryReader);
                componentMiner.DigCellFace = componentMiner.NetDigCellFace;
            }
            else
            {
                componentMiner.NetDigCellFace = null;
                componentMiner.DigCellFace = null;
            }
            componentMiner.NetDigProgress = binaryReader.ReadSingle();
            componentMiner.m_netlastPokingPhase = binaryReader.ReadSingle();
            componentMiner.NetPokingPhase = binaryReader.ReadSingle();
            componentMiner.NetDig(ReadTerrainRayCast(binaryReader), componentMiner.NetDigProgress);
        }
        public static byte[] SerializePlace(BlockPlacementData blockPlacementData, int blockvalue)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteBlockPlaceMentData(binaryWriter, blockPlacementData);
            binaryWriter.Write(blockvalue);
            return memoryStream.ToArray();
        }
        public static void DeSerializePlace(byte[] data, string guid)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            BlockPlacementData blockPlacementData = ReadBlockPlaceMentData(binaryReader);
            int blockvalue = binaryReader.ReadInt32();
            Point3 point = CellFace.FaceToPoint3(blockPlacementData.CellFace.Face);
            int num2 = blockPlacementData.CellFace.X + point.X;
            int num3 = blockPlacementData.CellFace.Y + point.Y;
            int num4 = blockPlacementData.CellFace.Z + point.Z;
            if (!SubsystemTerrain.IsChunkAllowToModify(new Vector3(num2,num3,num4), guid)) return;
            ProjectNet.subsystemTerrain.DestroyCell(0, num2, num3, num4, blockPlacementData.Value, noDrop: false, noParticleSystem: false);
            ProjectNet.subsystemAudio.PlaySound("Audio/BlockPlaced", 1f, 0f, new Vector3(blockPlacementData.CellFace.X, blockPlacementData.CellFace.Y, blockPlacementData.CellFace.Z), 5f, autoDelay: false);
            SubsystemBlockBehavior[] blockBehaviors = ProjectNet.subsystemBlockBehaviors.GetBlockBehaviors(Terrain.ExtractContents(blockvalue));
            for (int i = 0; i < blockBehaviors.Length; i++)
            {
                blockBehaviors[i].OnItemPlaced(num2, num3, num4, ref blockPlacementData, blockvalue);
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
        public static byte[] SerializeInventoryAdd(int ID, int slotIndex, int value, int count)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ID);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInventoryAdd(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int ID = binaryReader.ReadInt32();
            int slotindex = binaryReader.ReadInt32();
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            IInventory inventory = ProjectNet.inventories.FindInventoryById(ID);
            if (inventory == null)
                return;
            Log.Debug($"添加物品{slotindex}, {value}, {count}");
            inventory.AddNetSlotItems(slotindex, value, count);
        }

        public static byte[] SerializeAcquireItems(int ID, int value, int count)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ID);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            return memoryStream.ToArray();
        }
        public static void DeSerializeAcquireItems(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int ID = binaryReader.ReadInt32();
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            IInventory inventory = ProjectNet.inventories.FindInventoryById(ID);
            Log.Debug($"添加物品2 {ID}, {value}, {count}, {inventory == null}");
            if (inventory == null) return;
            ComponentInventoryBase.AcquireItemsLogic(inventory, value, count);
        }

        public static byte[] SerializeProcessSlotItems(int ID, int slotIndex, int value, int count, int processCount)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ID);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            binaryWriter.Write(processCount);
            return memoryStream.ToArray();
        }
        public static void DeSerializeProcessSlotItems(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int ID = binaryReader.ReadInt32();
            int slotindex = binaryReader.ReadInt32();
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            int processCount = binaryReader.ReadInt32();
            IInventory inventory = ProjectNet.inventories.FindInventoryById(ID);
            if (inventory == null) return;
            inventory.ProcessNetSlotItems(slotindex, value, count, processCount);
        }
        public static byte[] SerializeInventoryRemove(int ID, int slotIndex, int count)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ID);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(count);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInventoryRemove(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int ID = binaryReader.ReadInt32();
            int slotindex = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            IInventory inventory = ProjectNet.inventories.FindInventoryById(ID);
            if (inventory == null) return;
            inventory.RemoveNetSlotItems(slotindex, count);
        }
        public static byte[] SerializeInventoryDropItem(int slotIndex, Vector3 position, Vector3 velocity)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(slotIndex);
            WriteVector3(binaryWriter, position);
            WriteVector3(binaryWriter, velocity);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInventoryDropItem(byte[] data, IInventory inventory)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            inventory.DropNetSlotItems(binaryReader.ReadInt32(), ReadVector3(binaryReader), ReadVector3(binaryReader));
        }
        public static byte[] SerializeRequestPickableRemove(Pickable pick)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(pick.Id);
            return memoryStream.ToArray();
        }
        public static void DeserializeRequestPickableRemove(byte[] data, SubsystemPickables pick, Client c)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            pick.RequestPickableRemove(binaryReader.ReadUInt16(), c);
        }
        public static byte[] SerializePickableAdd(ushort id, int value, int count, Vector3 position, Vector3? velocity, double CreationTime)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            binaryWriter.Write(id);
            WriteVector3(binaryWriter, position);
            binaryWriter.Write(velocity.HasValue);
            if (velocity.HasValue) WriteVector3(binaryWriter, velocity.Value);
            return memoryStream.ToArray();
        }
        public static void DeSerializePickableAdd(byte[] data, SubsystemPickables subsystemPickables)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Vector3? velocity = null;
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            ushort id = binaryReader.ReadUInt16();
            Vector3 position = ReadVector3(binaryReader);
            if (binaryReader.ReadBoolean())
            {
                velocity = ReadVector3(binaryReader);
            }
            subsystemPickables.AddNetPickable(id, value, count, position, velocity, null, ProjectNet.subsystemGameInfo.TotalElapsedGameTime);
        }
        public static byte[] SerializePickableRemove(List<Pickable> pickables)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(pickables.Count);
            for (int i = 0; i<pickables.Count; i++) {
                binaryWriter.Write(pickables[i].Id);
                binaryWriter.Write(pickables[i].PlayPickupSound);
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializePickableRemove(byte[] data, SubsystemPickables subsystemPickables)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int len = binaryReader.ReadInt32();
            for (int i=0;i<len;i++) {
                ushort l = binaryReader.ReadUInt16();
                bool playSound = binaryReader.ReadBoolean();
                subsystemPickables.RemoveNetPickable(l, playSound);
            }
        }
        public static byte[] SerializePlayerMsg(string msg)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(msg);
            return memoryStream.ToArray();
        }
        public static void DeSerializePlayerMsg(byte[] data, GameWidget gameWidget)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            gameWidget.messageWidget.AddNetMsg(binaryReader.ReadString());
        }
        public static byte[] SerializePlayerMsgList(List<string> msgs)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(msgs.Count);
            foreach (string msg in msgs)
            {
                binaryWriter.Write(msg);
            }
            return memoryStream.ToArray();
        }
        public static byte[] DeSerializePlayerMsgList(byte[] data, GameWidget gameWidget)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int count = binaryReader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                gameWidget.messageWidget.AddNetMsg(binaryReader.ReadString());
            }
            return memoryStream.ToArray();
        }
        public static byte[] SerializeComponentBody(ComponentBody body)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            ComponentBirdModel componentBirdModel = body.Entity.FindComponent<ComponentBirdModel>();
            binaryWriter.Write(body.CreatetureID);//4字节
            WriteVector3(binaryWriter, body.Position);//12字节
            WriteQuaternion(binaryWriter, body.Rotation);//16字节
            WriteVector3(binaryWriter, body.Velocity);//12字节
            binaryWriter.Write(componentBirdModel != null);
            if (componentBirdModel != null)
            {
                binaryWriter.Write(componentBirdModel.FlyPhase);
                binaryWriter.Write(componentBirdModel.HeadShakeOrder);
                binaryWriter.Write(componentBirdModel.MovementAnimationPhase);
            }
            return memoryStream.ToArray();
        }
        public static void DeserializeComponentBody(byte[] data, SubsystemCreatureSpawn subsystemCreatureSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int CreatureID = binaryReader.ReadInt32();
            ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(CreatureID);
            if (componentBody != null)
            {
                componentBody.netPosition.Value = ReadVector3(binaryReader);
                componentBody.netRotation.Value = ReadQuaternion(binaryReader);
                componentBody.Velocity = ReadVector3(binaryReader);
                if (binaryReader.ReadBoolean())
                {
                    ComponentBirdModel componentBirdModel = componentBody.Entity.FindComponent<ComponentBirdModel>();
                    if (componentBody != null)
                    {
                        componentBirdModel.netFlyPhase.Value = binaryReader.ReadSingle();
                        componentBirdModel.HeadShakeOrder = binaryReader.ReadSingle();
                        componentBirdModel.MovementAnimationPhase = binaryReader.ReadSingle();
                    }
                }
            }
        }
        public static byte[] SerializeComponentbody(ComponentBody[] Bodies)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(Bodies.Length);
            for (int i = 0; i < Bodies.Length; i++)
            {
                ComponentBody body = Bodies[i];
                ComponentBirdModel componentBirdModel = body.Entity.FindComponent<ComponentBirdModel>();
                binaryWriter.Write(body.CreatetureID);//4字节
                WriteVector3(binaryWriter, body.Position);//12字节
                WriteQuaternion(binaryWriter, body.Rotation);//16字节
                WriteVector3(binaryWriter, body.Velocity);//12字节
                binaryWriter.Write(componentBirdModel!=null);
                if (componentBirdModel != null) {
                    binaryWriter.Write(componentBirdModel.FlyPhase);
                    binaryWriter.Write(componentBirdModel.HeadShakeOrder);
                    binaryWriter.Write(componentBirdModel.MovementAnimationPhase);
                }

            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeComponentbody(byte[] data, SubsystemCreatureSpawn subsystemCreatureSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Dictionary<int, ComponentBody> ServerCreatures = new Dictionary<int, ComponentBody>();
            int len = binaryReader.ReadInt32();
            for (int i = 0; i < len; i++)
            {
                int CreatureID = binaryReader.ReadInt32();
                ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(CreatureID);
                if (componentBody != null)
                {
                    componentBody.netPosition.Value = ReadVector3(binaryReader);
                    componentBody.netRotation.Value = ReadQuaternion(binaryReader);
                    componentBody.Velocity = ReadVector3(binaryReader);
                    if (binaryReader.ReadBoolean()) {
                        ComponentBirdModel componentBirdModel = componentBody.Entity.FindComponent<ComponentBirdModel>();
                        if (componentBody != null) {
                            componentBirdModel.netFlyPhase.Value = binaryReader.ReadSingle();
                            componentBirdModel.HeadShakeOrder = binaryReader.ReadSingle();
                            componentBirdModel.MovementAnimationPhase = binaryReader.ReadSingle();
                        }
                    }
                    ServerCreatures.Add(CreatureID, componentBody);
                }
                else
                {
                    // 保证后面的数据读取正常
                    ReadVector3(binaryReader);
                    ReadQuaternion(binaryReader);
                    ReadVector3(binaryReader);
                    if (binaryReader.ReadBoolean())
                    {
                        binaryReader.ReadSingle();
                        binaryReader.ReadSingle();
                        binaryReader.ReadSingle();
                    }
                }
            }
            foreach (var componentCreature in subsystemCreatureSpawn.Creatures.Where((c) => c.Entity.FindComponent<ComponentPlayer>() == null))
            {
                if (!ServerCreatures.ContainsKey(componentCreature.ComponentBody.CreatetureID)) {
                    ComponentSpawn spawn = componentCreature.Entity.FindComponent<ComponentSpawn>();
                    if (spawn != null)
                    {
                        spawn.Despawn();
                        Log.Debug("删除失去同步的生物" + componentCreature);
                    }
                }
            }
        }
        public static byte[] SerializeInjure(bool hasAttacker, int fromCreature, int toCreature, float amount, string msg, bool dead)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(hasAttacker);
            if(hasAttacker)binaryWriter.Write(fromCreature);
            binaryWriter.Write(toCreature);
            binaryWriter.Write(amount);
            binaryWriter.Write(msg);
            binaryWriter.Write(dead);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInjure(byte[] data, SubsystemCreatureSpawn subsystemCreatureSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool hasAttacker = binaryReader.ReadBoolean();
            ComponentCreature fromComponentCreature = null;
            if (hasAttacker)
            {
                int fromCreature = binaryReader.ReadInt32();
                fromComponentCreature = subsystemCreatureSpawn.FindBodyByCreatureID(fromCreature);
            }
            int toCreature = binaryReader.ReadInt32();
            ComponentCreature toComponentCreature = subsystemCreatureSpawn.FindBodyByCreatureID(toCreature);
            float amount = binaryReader.ReadSingle();
            string cuase = binaryReader.ReadString();
            bool dead = binaryReader.ReadBoolean();
            if (toComponentCreature != null)
            {
                toComponentCreature.ComponentHealth.NetInjure(amount, fromComponentCreature, cuase, dead);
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
        public static byte[] SerializePlayerUse(Ray3 ray)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteRay3(binaryWriter, ray);
            return memoryStream.ToArray();
        }
        public static byte[] DeSerializePlayerUse(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Ray3 ray = ReadRay3(binaryReader);
            componentPlayer.ComponentMiner.NetUse(ray);
            return memoryStream.ToArray();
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
        public static byte[] SerializePlayerHit(int toID, Vector3 hitPoint, Vector3 hitDirection)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(toID);
            WriteVector3(binaryWriter, hitPoint);
            WriteVector3(binaryWriter, hitDirection);
            return memoryStream.ToArray();
        }
        public static void DeSerializePlayerHit(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int cid = binaryReader.ReadInt32();
            ComponentCreature componentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(cid);
            if (componentCreature != null &&componentPlayer!=null)
            {//防止null报错
                componentPlayer.ComponentMiner.NetHit(componentCreature.ComponentBody, ReadVector3(binaryReader), ReadVector3(binaryReader));
            }
        }
        public static byte[] SerializePlayerInteract(TerrainRaycastResult raycastResult,string guid)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(guid);
            WriteTerrainRayCast(binaryWriter,raycastResult);
            return memoryStream.ToArray();
        }
        public static void DeSerializePlayerInteract(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            string guid = binaryReader.ReadString();
            TerrainRaycastResult raycastResult = ReadTerrainRayCast(binaryReader);
            ComponentPlayer componentPlayer = ProjectNet.subsystemPlayers.ComponentPlayers.Where(cp=>cp.PlayerData.PlayerGUID==guid).FirstOrDefault();
            Log.Debug("Interact "+guid);
            if (componentPlayer != null) componentPlayer.ComponentMiner.NetInteract(raycastResult);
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
        public static byte[] SerializeSubssytemPlantOnPoll(int value, int x, int y, int z, int pollPass)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(value);
            binaryWriter.Write(x);
            binaryWriter.Write(y);
            binaryWriter.Write(z);
            binaryWriter.Write(pollPass);

            return memoryStream.ToArray();
        }
        public static byte[] DeSerializeSubssytemPlantOnPoll(byte[] data, SubsystemPlantBlockBehavior subsystemPlant)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            subsystemPlant.NetOnPoll(binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32());
            return memoryStream.ToArray();
        }
        public static byte[] SerializePlayerAim(Ray3 aim, AimState state)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteRay3(binaryWriter, aim);
            binaryWriter.Write((int)state);
            return memoryStream.ToArray();
        }

        public static byte[] DeSerializePlayerAim(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Ray3 ray = ReadRay3(binaryReader);
            AimState state = (AimState)binaryReader.ReadInt32();
            componentPlayer.ComponentMiner.NetAim(ray, state);
            return memoryStream.ToArray();
        }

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

        public static byte[] SerializeDropAll(Vector3 vector)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteVector3(binaryWriter, vector);
            return memoryStream.ToArray();
        }

        public static Vector3 DeSerializeDropAll(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            return ReadVector3(binaryReader);
        }

        public static byte[] SerializePlayerData()
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            List<PlayerData> players = new List<PlayerData>();
            //序列化除主机的其它玩家
            foreach (PlayerData data in ProjectNet.subsystemPlayers.PlayersData)
            {
                //if (!data.IsMainPlayer)
                players.Add(data);
            }
            binaryWriter.Write((byte)players.Count);
            foreach (PlayerData data in players)
            {
                binaryWriter.Write(data.PlayerGUID);
                binaryWriter.Write((byte)data.PlayerIndex);
                binaryWriter.Write(data.CreatureID);
                binaryWriter.Write(data.Name);
                binaryWriter.Write((byte)data.PlayerClass);
                binaryWriter.Write(data.CharacterSkinName);
                binaryWriter.Write(data.FirstSpawnTime);
                binaryWriter.Write(data.LastSpawnTime);
                binaryWriter.Write(data.Level);
                WriteVector3(binaryWriter, data.SpawnPosition);

                binaryWriter.Write(data.slots.Count);
                for (int i = 0; i < data.slots.Count; i++)
                {
                    ComponentInventoryBase.Slot slot = data.slots[i];
                    binaryWriter.Write(slot.Count);
                    binaryWriter.Write(slot.Value);
                }
            }
            return memoryStream.ToArray();
        }

        public static void DeSerializePlayerData(byte[] data)
        {
            Log.Information($"my guid: {SettingsManager.UserId}");
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int count = binaryReader.ReadByte();
            for (int i = 0; i < count; i++)
            {
                PlayerData playerData = new PlayerData(ProjectNet.project);
                playerData.PlayerGUID = binaryReader.ReadString();
                playerData.PlayerIndex = binaryReader.ReadByte();
                playerData.CreatureID = binaryReader.ReadInt32();
                playerData.Name = binaryReader.ReadString();
                playerData.NeedResetPosition = false;
                playerData.PlayerClass = (PlayerClass)binaryReader.ReadByte();
                playerData.CharacterSkinName = binaryReader.ReadString();
                playerData.FirstSpawnTime = binaryReader.ReadDouble();
                playerData.SpawnsCount = 1;
                playerData.LastSpawnTime = binaryReader.ReadDouble();
                playerData.Level = binaryReader.ReadSingle();
                playerData.SpawnPosition = ReadVector3(binaryReader);

                int len = binaryReader.ReadInt32();
                for (int j = 0; j < len; j++)
                {
                    playerData.slots.Add(new ComponentInventoryBase.Slot() { Count = binaryReader.ReadInt32(), Value = binaryReader.ReadInt32() });
                }
                if (ProjectNet.subsystemPlayers.PlayersData.All(pa => pa.PlayerGUID != playerData.PlayerGUID))
                {
                    ProjectNet.subsystemPlayers.AddPlayerData(playerData);
                }
                var dict = new TemplatesDatabase.ValuesDictionary();
                playerData.Save(dict);
                XElement node = new XElement("Values");
                dict.Save(node);
                Log.Information(node.ToString());
            }
            if (!ReadyToPlay)
            {
                ProjectNet.project.PlayNet();
                DialogsManager.HideAllDialogs();
                ReadyToPlay = true;
                //Package package = Net.MakePackage(PackageFlag.PlayerMsgList);
                //Net.SendPackage(package, Net.Server);
            }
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
                    var client = Net.Peers.FirstOrDefault(c => c.ID != p.FromClientID && c.GUID == p.Guid);
                    if (client != null)
                    {
                        if (Time.RealTime - client.lastRecived > 1.5f)
                        {
                            Net.RemoveClient(client);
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
            //Package package1 = Net.MakePackage(PackageFlag.Hello, data);
            //Net.SendPackage(package1, con);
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

        public static byte[] SerializeSignData(Point3 point3, string[] lines, Color[] colors, string url)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WritePoint3(binaryWriter, point3);
            binaryWriter.Write(url);
            binaryWriter.Write((byte)colors.Length);
            foreach (Color color in colors)
            {
                WriteColor(binaryWriter, color);
            }
            binaryWriter.Write((byte)lines.Length);
            foreach (string s in lines)
            {
                binaryWriter.Write(s);
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeSignData(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Point3 point3 = ReadPoint3(binaryReader);
            string url = binaryReader.ReadString();
            int clen = binaryReader.ReadByte();
            Color[] colors = new Color[clen];
            for (int i = 0; i < clen; i++)
            {
                colors[i] = ReadColor(binaryReader);
            }
            int llen = binaryReader.ReadByte();
            string[] lines = new string[llen];
            for (int i = 0; i < clen; i++)
            {
                lines[i] = binaryReader.ReadString();
            }
            SubsystemSignBlockBehavior signBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemSignBlockBehavior>();
            signBlockBehavior.SetSignData(point3, lines, colors, url);
        }
        public static byte[] SerializeOwnChunk(string guid,Point2 point2, bool DelOrAdd)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(guid);
            WritePoint2(binaryWriter, point2);
            binaryWriter.Write(DelOrAdd);
            return memoryStream.ToArray();
        }
        public static void DeSerializeOwnChunk(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            string playerGuid = binaryReader.ReadString();
            Point2 point = ReadPoint2(binaryReader);
            bool DelOrAdd = binaryReader.ReadBoolean();
            List<Point2> points = SubsystemTerrain.GetAllUserOwnChunks(playerGuid);
            if (DelOrAdd)
            {//删除
                if (points.Contains(point)) points.Remove(point);
            }
            else
            {//添加
                if (!SubsystemTerrain.UserChunks.ContainsKey(playerGuid))
                {
                    points.Add(point);
                    SubsystemTerrain.UserChunks.Add(playerGuid, points);
                }
                else
                {
                    points.Add(point);
                }
            }
        }

        public static byte[] SerializeFurnitureDesign(FurnitureDesign furnitureDesign, CellFace start, Vector3 direction)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteCellFace(binaryWriter, start);
            WriteVector3(binaryWriter, direction);
            return memoryStream.ToArray();
        }
        public static void DeSerializeFurnitureDesign(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            CellFace start = ReadCellFace(binaryReader);
            Vector3 direction = ReadVector3(binaryReader);
            SubsystemFurnitureBlockBehavior furnitureBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemFurnitureBlockBehavior>();
            furnitureBlockBehavior.ScanNetDesign(start, direction);
        }
        public static void WriteProjectile(BinaryWriter binaryWriter, Projectile projectile)
        {

            WriteVector3(binaryWriter, projectile.AngularVelocity);
            WriteVector3(binaryWriter, projectile.Position);
            WriteVector3(binaryWriter, projectile.Rotation);
            WriteVector3(binaryWriter, projectile.TrailOffset);
            WriteVector3(binaryWriter, projectile.Velocity);
            binaryWriter.Write(projectile.IsIncendiary);
            binaryWriter.Write(projectile.IsInWater);
            binaryWriter.Write(projectile.LastNoiseTime);
            binaryWriter.Write(projectile.Light);
            binaryWriter.Write(projectile.NoChunk);
            binaryWriter.Write((byte)projectile.ProjectileStoppedAction);
            binaryWriter.Write(projectile.Value);
        }
        public static Projectile ReadProjectile(BinaryReader binaryReader)
        {
            Projectile projectile = new Projectile();
            projectile.AngularVelocity = ReadVector3(binaryReader);
            projectile.Position = ReadVector3(binaryReader);
            projectile.Rotation = ReadVector3(binaryReader);
            projectile.TrailOffset = ReadVector3(binaryReader);
            projectile.Velocity = ReadVector3(binaryReader);
            projectile.IsIncendiary = binaryReader.ReadBoolean();
            projectile.IsInWater = binaryReader.ReadBoolean();
            projectile.LastNoiseTime = binaryReader.ReadDouble();
            projectile.Light = binaryReader.ReadInt32();
            projectile.NoChunk = binaryReader.ReadBoolean();
            projectile.ProjectileStoppedAction = (ProjectileStoppedAction)binaryReader.ReadByte();
            projectile.Value = binaryReader.ReadInt32();
            return projectile;
        }

        public static byte[] SerializeExplode(BlockPlacementData data, uint s1, uint s2)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteBlockPlaceMentData(binaryWriter, data);
            binaryWriter.Write(s1);
            binaryWriter.Write(s2);
            return memoryStream.ToArray();
        }
        public static void DeSerializeExplode(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            BlockPlacementData place = ReadBlockPlaceMentData(binaryReader);
            uint s1 = binaryReader.ReadUInt32();
            uint s2 = binaryReader.ReadUInt32();
            SubsystemExplosions.m_random.m_s0 = s1;
            SubsystemExplosions.m_random.m_s1 = s2;
            ProjectNet.subsystemExplosions.TryNetExplodeBlock(place.CellFace.X, place.CellFace.Y, place.CellFace.Z, place.Value);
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
        public static byte[] SerializeDispenserModeChange(Point3 point3,byte mode)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WritePoint3(binaryWriter,point3);
            binaryWriter.Write(mode);
            return memoryStream.ToArray();
        }
        public static void DeSerializeDispenserModeChange(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Point3 point3 = ReadPoint3(binaryReader);
            byte mode = binaryReader.ReadByte();
            int v = ProjectNet.subsystemTerrain.Terrain.GetCellValueFast(point3.X, point3.Y, point3.Z);
            v = Terrain.ReplaceData(v, mode);
            ProjectNet.subsystemTerrain.ChangeCell(point3.X, point3.Y, point3.Z, v);
        }


        public static byte[] SerializeComponentMount(int fromID, int toID, bool IsMount)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(IsMount);
            binaryWriter.Write(fromID);
            binaryWriter.Write(toID);
            return memoryStream.ToArray();
        }
        public static void DeSerializeComponentMount(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool IsMount = binaryReader.ReadBoolean();
            int fromID = binaryReader.ReadInt32();
            int toID = binaryReader.ReadInt32();
            ComponentCreature fromCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(fromID);
            if (fromCreature == null) return;
            ComponentRider fromRider = fromCreature.Entity.FindComponent<ComponentRider>();
            if (IsMount)
            {
                ComponentBody toBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
                if (toBody != null)
                {
                    ComponentMount toMount = toBody.Entity.FindComponent<ComponentMount>();
                    if (fromRider.Mount == null) fromRider.StartNetMounting(toMount);
                }
            }
            else if (fromRider.Mount != null) fromRider.StartNetDismounting();
        }
    }
}
