using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Engine;
using System.Collections.Generic;
using GameEntitySystem;
using System.Xml.Linq;
using System.IO.Compression;
using System.Linq;

namespace Game.NetWork
{
    public static class CommonLib
    {
        public static NetWorkServer NetWorkServer = new NetWorkServer();
        public static NetWorkClient NetWorkClient = new NetWorkClient();
        public static bool ReadyToPlay = false;
        //public static string IP = "47.95.244.222
        public static string IP = "127.0.0.1";
        public static int MType
        {
            get
            {
                if (NetWorkServer.isServer) return 1;
                else if (NetWorkClient._connected) return 2;
                else return 0;
            }

        }

        public enum EditableItemType { 
        MemoryBank,TruthTable,AdjustableDelayGate,
            Battery, Piston
        }

        public enum PackageFlag
        {
            Hello, SubsystemTerrain, GetPlayer, PlayerInput, PlayerDig, LoadChunkBlocks, Place, ActiveSlotIndexChange,
            PlayerInventoryChange, EntityInventoryChange, InventoryAdd, InventoryRemove, InventoryDropAll, InventoryDropItem, ProcessSlotItems,
            Pickable, PickableRemove, PlayerMsg, PlayerMsgList, ComponentBody, AddBody, RemoveBody, PlayerUse, PlayerHit, SpawnEntity, DeSpawnEntity,
            SubsystemGrass, SubsystemPlantUpdate, SubsystemPlantOnPoll, PlayerAim, MakeLightningStrike, ServerInfo,PlayerQuit,Injure,
            EditableItem, StartFlu, Sneeze, FluEffect

        }
        public static byte[] Serialize(Package package)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            package.packageHeader.Serialize(ref binaryWriter, out long SizePos);
            package.packageData.Serialize(ref binaryWriter, out long Size);
            binaryWriter.Seek((int)SizePos, SeekOrigin.Begin);
            binaryWriter.Write((int)Size);
            return memoryStream.ToArray();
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
        public static byte[] Compress(Stream stream)
        {
            using (MemoryStream outStream = new MemoryStream())
            {
                using (GZipStream zipStream = new GZipStream(outStream, CompressionMode.Compress, true))
                {
                    stream.Position = 0L;
                    byte[] data = new byte[stream.Length];
                    stream.Read(data, 0, (int)stream.Length);
                    zipStream.Write(data, 0, (int)stream.Length);
                    zipStream.Close(); //很重要，必须关闭，否则无法正确解压
                    return outStream.ToArray();
                }
            }
        }
        public static byte[] Compress(byte[] datas)
        {
            MemoryStream memoryStream = new MemoryStream(datas);
            using (MemoryStream outStream = new MemoryStream())
            {
                using (GZipStream zipStream = new GZipStream(outStream, CompressionMode.Compress, true))
                {
                    memoryStream.Position = 0L;
                    byte[] data = new byte[memoryStream.Length];
                    memoryStream.Read(data, 0, (int)memoryStream.Length);
                    zipStream.Write(data, 0, (int)memoryStream.Length);
                    zipStream.Close(); //很重要，必须关闭，否则无法正确解压
                    return outStream.ToArray();
                }
            }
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
            binaryWriter.Write(quaternion.X);
            binaryWriter.Write(quaternion.Y);
            binaryWriter.Write(quaternion.Z);
            binaryWriter.Write(quaternion.W);
        }
        public static Quaternion ReadQuaternion(BinaryReader binaryReader)
        {
            return new Quaternion(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }
        public static void WriteRay3(BinaryWriter binaryWriter, Ray3 ray3)
        {
            WriteVector3(binaryWriter, ray3.Position);
            WriteVector3(binaryWriter, ray3.Direction);
        }
        public static Ray3 ReadRay3(BinaryReader binaryReader)
        {
            Ray3 ray3 = new Ray3(ReadVector3(binaryReader), ReadVector3(binaryReader));
            return ray3;
        }
        public static void WriteCellFace(BinaryWriter binaryWriter, CellFace cellFace)
        {
            binaryWriter.Write(cellFace.X);
            binaryWriter.Write(cellFace.Y);
            binaryWriter.Write(cellFace.Z);
            binaryWriter.Write(cellFace.Face);
        }
        public static CellFace ReadCellFace(BinaryReader binaryReader)
        {
            return new CellFace(binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32());
        }
        public static void WriteTerrainRayCast(BinaryWriter binaryWriter, TerrainRaycastResult terrainRaycastResult)
        {
            WriteCellFace(binaryWriter, terrainRaycastResult.CellFace);
            WriteVector3(binaryWriter, terrainRaycastResult.Ray.Position);
            WriteVector3(binaryWriter, terrainRaycastResult.Ray.Direction);
            binaryWriter.Write(terrainRaycastResult.CollisionBoxIndex);
            binaryWriter.Write(terrainRaycastResult.Distance);
            binaryWriter.Write(terrainRaycastResult.Value);
        }
        public static TerrainRaycastResult ReadTerrainRayCast(BinaryReader binaryReader)
        {
            return new TerrainRaycastResult() { CellFace = ReadCellFace(binaryReader), Ray = new Ray3() { Position = ReadVector3(binaryReader), Direction = ReadVector3(binaryReader) }, CollisionBoxIndex = binaryReader.ReadInt32(), Distance = binaryReader.ReadSingle(), Value = binaryReader.ReadInt32() };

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
        public static byte[] SerializePlayerInput(ComponentPlayer player, SubsystemTimeOfDay subsystemTimeOfDay)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteQuaternion(binaryWriter, player.ComponentBody.Rotation);
            WriteVector3(binaryWriter,player.ComponentBody.Position);
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookAngles);
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookOrder);
            binaryWriter.Write(player.ComponentLocomotion.LookSpeed);
            binaryWriter.Write(player.ComponentLocomotion.WalkOrder.HasValue);
            if (player.ComponentLocomotion.WalkOrder.HasValue)
            WriteVector2(binaryWriter, player.ComponentLocomotion.WalkOrder.Value);
            binaryWriter.Write(player.ComponentLocomotion.WalkSpeed);
            binaryWriter.Write(player.ComponentLocomotion.TurnSpeed);
            WriteVector2(binaryWriter, player.ComponentLocomotion.TurnOrder);
            binaryWriter.Write(player.ComponentLocomotion.LadderValue.HasValue);
            if (player.ComponentLocomotion.LadderValue.HasValue) binaryWriter.Write(player.ComponentLocomotion.LadderValue.Value);
            binaryWriter.Write(player.ComponentBody.IsSneaking);
            WriteVector3(binaryWriter, player.ComponentBody.Velocity);
            binaryWriter.Write(player.ComponentInput.PlayerInput.SelectInventorySlot.HasValue);
            if (player.ComponentInput.PlayerInput.SelectInventorySlot.HasValue) binaryWriter.Write(player.ComponentInput.PlayerInput.SelectInventorySlot.Value);
            binaryWriter.Write(player.ComponentMiner.Inventory.ActiveSlotIndex);
            bool needUpdateTime = CommonLib.MType == 1 && ProjectNet.subsystemTime.PeriodicGameTimeEvent(3.0, 0);
            binaryWriter.Write(needUpdateTime);
            if (needUpdateTime) binaryWriter.Write(subsystemTimeOfDay.TimeOfDayOffset);
            binaryWriter.Write(player.ComponentInput.PlayerInput.Dig.HasValue);
            binaryWriter.Write(player.ComponentVitalStats.Temperature);
            binaryWriter.Write(player.ComponentVitalStats.Stamina);
            binaryWriter.Write(player.ComponentVitalStats.Sleep);
            binaryWriter.Write(player.ComponentVitalStats.Wetness);
            binaryWriter.Write(player.ComponentVitalStats.Food);
            return memoryStream.ToArray();
        }
        public static PlayerInput DeSerializePlayerInput(byte[] data, ComponentPlayer player, SubsystemTimeOfDay subsystemTimeOfDay)
        {
            PlayerInput playerInput = new PlayerInput();
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            player.ComponentBody.Rotation = ReadQuaternion(binaryReader);
            player.ComponentBody.Position = ReadVector3(binaryReader);
            player.ComponentLocomotion.LookAngles = ReadVector2(binaryReader);
            player.ComponentLocomotion.LookOrder = ReadVector2(binaryReader);
            player.ComponentLocomotion.LookSpeed = binaryReader.ReadSingle();
            bool flag = false;
            flag = binaryReader.ReadBoolean();
            if (flag) player.ComponentLocomotion.WalkOrder = ReadVector2(binaryReader);
            player.ComponentLocomotion.WalkSpeed = binaryReader.ReadSingle();
            player.ComponentLocomotion.TurnSpeed = binaryReader.ReadSingle();
            player.ComponentLocomotion.TurnOrder = ReadVector2(binaryReader);
            flag = binaryReader.ReadBoolean();
            if (flag) player.ComponentLocomotion.LadderValue = binaryReader.ReadInt32();
            player.ComponentBody.IsSneaking = binaryReader.ReadBoolean();
            player.ComponentBody.Velocity = ReadVector3(binaryReader);
            if (binaryReader.ReadBoolean()) player.ComponentInput.m_playerInput.SelectInventorySlot = binaryReader.ReadInt32();
            else player.ComponentInput.m_playerInput.SelectInventorySlot = null;
            player.ComponentMiner.Inventory.ActiveSlotIndex = binaryReader.ReadInt32();
            if (binaryReader.ReadBoolean()) if (CommonLib.MType == 2) subsystemTimeOfDay.TimeOfDayOffset = binaryReader.ReadDouble();
            if (!binaryReader.ReadBoolean())
            {
                player.m_isDigBlocked = false;
                player.ComponentMiner.m_digProgress = 0f;
                player.ComponentMiner.NetDigProgress = 0f;
                player.ComponentMiner.NetDigCellFace = null;
            }
            player.ComponentVitalStats.Temperature = binaryReader.ReadSingle();
            player.ComponentVitalStats.Stamina = binaryReader.ReadSingle();
            player.ComponentVitalStats.Sleep = binaryReader.ReadSingle();
            player.ComponentVitalStats.Wetness = binaryReader.ReadSingle();
            player.ComponentVitalStats.Food = binaryReader.ReadSingle();
            return playerInput;
        }
        public static void WriteTerrainChunk(BinaryWriter binaryWriter, TerrainChunk chunk)
        {
            binaryWriter.Write(chunk.Coords.X);
            binaryWriter.Write(chunk.Coords.Y);
            binaryWriter.Write((int)chunk.State);
            binaryWriter.Write(chunk.DowngradedState.HasValue);
            if (chunk.DowngradedState.HasValue)
            {
                binaryWriter.Write((int)chunk.DowngradedState.Value);
            }
            binaryWriter.Write((int)chunk.ThreadState);
            binaryWriter.Write(chunk.UpgradedState.HasValue);
            if (chunk.UpgradedState.HasValue)
            {
                binaryWriter.Write((int)chunk.UpgradedState.Value);
            }
            for (int i = 0; i < 65535; i++)
            {
                binaryWriter.Write(chunk.Cells[i]);
            }
            for (int i = 0; i < 256; i++)
            {
                binaryWriter.Write(chunk.Shafts[i]);
            }
        }
        public static TerrainChunk ReadTerrainChunk(BinaryReader binaryReader, Terrain terrain)
        {
            Point2 point = new Point2(binaryReader.ReadInt32(), binaryReader.ReadInt32());
            TerrainChunk terrainChunk = terrain.GetChunkAtCoords(point.X, point.Y);
            terrainChunk.State = (TerrainChunkState)binaryReader.ReadInt32();
            if (binaryReader.ReadBoolean()) terrainChunk.DowngradedState = (TerrainChunkState)binaryReader.ReadInt32();
            else terrainChunk.DowngradedState = null;
            terrainChunk.ThreadState = (TerrainChunkState)binaryReader.ReadInt32();
            if (binaryReader.ReadBoolean()) terrainChunk.UpgradedState = (TerrainChunkState)binaryReader.ReadInt32();
            else terrainChunk.UpgradedState = null;
            for (int i = 0; i < 65535; i++)
            {
                terrainChunk.Cells[i] = binaryReader.ReadInt32();
            }
            for (int i = 0; i < 256; i++)
            {
                terrainChunk.Shafts[i] = binaryReader.ReadInt32();
            }
            return terrainChunk;
        }
        public static byte[] SerialiszePoint2List(List<Point2> points)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(points.Count);
            foreach (Point2 point in points)
            {
                WritePoint2(binaryWriter, point);
            }
            return memoryStream.ToArray();
        }
        public static List<Point2> DeSerialiszePoint2List(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int count = binaryReader.ReadInt32();
            List<Point2> points = new List<Point2>();
            for (int i = 0; i < count; i++)
            {
                points.Add(ReadPoint2(binaryReader));
            }
            return points;
        }

        public static byte[] SerializeTerrainChunks(TerrainChunk[] chunks)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(chunks.Length);
            foreach (TerrainChunk chunk in chunks)
            {
                if (chunk == null)
                {
                    binaryWriter.Write(false);
                }
                else
                {
                    binaryWriter.Write(true);//是否有chunk
                    WriteTerrainChunk(binaryWriter, chunk);
                }
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeTerrainChunks(byte[] data, SubsystemTerrain subsystemTerrain, SubsystemSky subsystemSky)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int count = binaryReader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                bool hasChunk = binaryReader.ReadBoolean();
                if (hasChunk)
                {
                    TerrainChunk terrainChunk = ReadTerrainChunk(binaryReader, subsystemTerrain.Terrain);
                    terrainChunk.ThreadState = TerrainChunkState.InvalidVertices2;
                    terrainChunk.WasUpgraded = true;
                    subsystemTerrain.TerrainUpdater.UpdateChunkSingleStep(terrainChunk, subsystemSky.SkyLightValue);
                }
            }
        }
        public static byte[] SerializeTerrainChunk(TerrainChunk chunk)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteTerrainChunk(binaryWriter, chunk);
            return memoryStream.ToArray();
        }
        public static void DeSerializeTerrainChunk(byte[] data, SubsystemTerrain subsystemTerrain, SubsystemSky subsystemSky)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            TerrainChunk terrainChunk = ReadTerrainChunk(binaryReader, subsystemTerrain.Terrain);
            subsystemTerrain.TerrainUpdater.UpdateChunkSingleStep(terrainChunk, subsystemSky.SkyLightValue);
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
            try {
                if (binaryReader.ReadByte() == 98 && binaryReader.ReadByte() == 76 && binaryReader.ReadByte() == 54 && binaryReader.ReadByte() == 32) return binaryReader.ReadString();
                else return "";
            } catch {
                return "";
            }
        }
        public static byte[] SerializeDig(ComponentPlayer player, TerrainRaycastResult terrainRaycastResult, bool finished = false)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(player.ComponentMiner.DigCellFace.HasValue);
            if (player.ComponentMiner.DigCellFace.HasValue) WriteCellFace(binaryWriter, player.ComponentMiner.DigCellFace.Value);
            if (!finished && player.ComponentMiner.DigProgress<1f) binaryWriter.Write(player.ComponentMiner.DigProgress);
            else if (!finished && player.ComponentMiner.DigProgress >= 1f) binaryWriter.Write(0.99f);
            else if(finished)binaryWriter.Write(1.1f);
            WriteTerrainRayCast(binaryWriter, terrainRaycastResult);
            return memoryStream.ToArray();
        }
        public static void DeSerializeDig(byte[] data, ComponentMiner componentMiner)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            if (binaryReader.ReadBoolean()) componentMiner.NetDigCellFace = ReadCellFace(binaryReader);
            else componentMiner.NetDigCellFace = null;
            componentMiner.NetDigProgress = binaryReader.ReadSingle();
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
        public static void DeSerializePlace(byte[] data, SubsystemTerrain subsystemTerrain, SubsystemAudio subsystemAudio)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            BlockPlacementData blockPlacementData = ReadBlockPlaceMentData(binaryReader);
            int blockvalue = binaryReader.ReadInt32();
            Point3 point = CellFace.FaceToPoint3(blockPlacementData.CellFace.Face);
            int num2 = blockPlacementData.CellFace.X + point.X;
            int num3 = blockPlacementData.CellFace.Y + point.Y;
            int num4 = blockPlacementData.CellFace.Z + point.Z;
            subsystemTerrain.DestroyCell(0, num2, num3, num4, blockPlacementData.Value, noDrop: false, noParticleSystem: false);
            subsystemAudio.PlaySound("Audio/BlockPlaced", 1f, 0f, new Vector3(blockPlacementData.CellFace.X, blockPlacementData.CellFace.Y, blockPlacementData.CellFace.Z), 5f, autoDelay: false);
            SubsystemBlockBehavior[] blockBehaviors = ProjectNet.subsystemBlockBehaviors.GetBlockBehaviors(Terrain.ExtractContents(blockvalue));
            for (int i = 0; i < blockBehaviors.Length; i++)
            {
                blockBehaviors[i].OnItemPlaced(num2, num3, num4, ref blockPlacementData, blockvalue);
            }
        }
        //发生操作数据包
        public static void SendOpratePackage(byte[] data, PackageFlag flag)
        {
            Package package = new Package(flag);
            package.Data = data;
            if (NetWorkClient._connected) NetWorkClient.SendPackage(package);
            else if (NetWorkServer.isServer) NetWorkServer.SendPackage(package);

        }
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
            IInventory inventory = ProjectNet.inventories.Where(p => p.InventoryId == ID).FirstOrDefault();
            if (inventory == null) return;
            inventory.AddNetSlotItems(slotindex,value,count);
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
            IInventory inventory = ProjectNet.inventories.Where(p => p.InventoryId == ID).FirstOrDefault();
            if (inventory == null) return;
            inventory.ProcessNetSlotItems(slotindex, value, count,processCount);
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
            IInventory inventory = ProjectNet.inventories.Where(p => p.InventoryId == ID).FirstOrDefault();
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
        public static byte[] SerializePickable(int id, int value, int count, Vector3 position, Vector3? velocity,double CreationTime)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            binaryWriter.Write(id);
            binaryWriter.Write(CreationTime);
            WriteVector3(binaryWriter, position);
            binaryWriter.Write(velocity.HasValue);
            if (velocity.HasValue) WriteVector3(binaryWriter, velocity.Value);
            return memoryStream.ToArray();
        }
        public static void DeSerializePickable(byte[] data, SubsystemPickables subsystemPickables)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Vector3? velocity = null;
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            int id = binaryReader.ReadInt32();
            double CreationTime = binaryReader.ReadDouble();
            Vector3 position = ReadVector3(binaryReader);
            if (binaryReader.ReadBoolean())
            {
                velocity = ReadVector3(binaryReader);
            }
            subsystemPickables.AddNetPickable(id, value, count, position, velocity, null,CreationTime);
        }
        public static byte[] SerializePickableRemove(int ID)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(ID);
            return memoryStream.ToArray();
        }
        public static void DeSerializePickableRemove(byte[] data, SubsystemPickables subsystemPickables)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            subsystemPickables.RemoveNetPickables(binaryReader.ReadInt32());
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
        public static byte[] SerializeComponentbody(ComponentCreature componentCreature)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(componentCreature.ComponentBody.CreatetureID);
            WriteVector3(binaryWriter, componentCreature.ComponentBody.Position);
            WriteVector3(binaryWriter, componentCreature.ComponentBody.Velocity);
            WriteQuaternion(binaryWriter, componentCreature.ComponentBody.Rotation);
            return memoryStream.ToArray();
        }
        public static void DeSerializeComponentbody(byte[] data, SubsystemCreatureSpawn subsystemCreatureSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int CreatureID = binaryReader.ReadInt32();
            ComponentCreature componentCreature = subsystemCreatureSpawn.FindBodyByCreatureID(CreatureID);
            if (componentCreature == null) return;
            ComponentBody componentBody = componentCreature.ComponentBody;
            if (componentBody != null)
            {
                componentBody.Position = ReadVector3(binaryReader);
                componentBody.Velocity = ReadVector3(binaryReader);
                componentBody.Rotation = ReadQuaternion(binaryReader);
            }

        }
        public static byte[] SerializeInjure(int fromCreature,int toCreature,float amount)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(fromCreature);
            binaryWriter.Write(toCreature);
            binaryWriter.Write(amount);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInjure(byte[] data, SubsystemCreatureSpawn subsystemCreatureSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int fromCreature = binaryReader.ReadInt32();
            int toCreature = binaryReader.ReadInt32();
            ComponentCreature fromComponentCreature = subsystemCreatureSpawn.FindBodyByCreatureID(fromCreature);
            ComponentCreature toComponentCreature = subsystemCreatureSpawn.FindBodyByCreatureID(toCreature);
            float amount = binaryReader.ReadSingle();
            if(toComponentCreature!=null)toComponentCreature.ComponentHealth.NetInjure(amount,fromComponentCreature,"");
        }
        public static byte[] SerializeEditableItem(EditableItemType editableItemType, bool isEditAsItem,int slotIndex, int id,CellFace cellFace, object obj,string guid)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write((byte)editableItemType);
            binaryWriter.Write(isEditAsItem);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(id);
            binaryWriter.Write(guid);
            WriteCellFace(binaryWriter,cellFace);
            switch (editableItemType) {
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
                default:break;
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
            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p=>p.PlayerGUID==guid).FirstOrDefault();
            IInventory inventory= playerData.ComponentPlayer.ComponentMiner.Inventory;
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
        public static byte[] DeSerializePlayerHit(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int cid = binaryReader.ReadInt32();
            ComponentCreature componentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(cid);
            if (componentCreature != null) {
                componentPlayer.ComponentMiner.NetHit(componentCreature.ComponentBody, ReadVector3(binaryReader), ReadVector3(binaryReader));
            }
            return memoryStream.ToArray();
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
            subsystemSpawn.NetSpawnEntity(spawnEntityData, cid, ReadQuaternion(binaryReader));
            return memoryStream.ToArray();
        }
        public static byte[] SerializeDeSpawnEntity(int CreatureID, SpawnEntityData data, Quaternion rotation)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(CreatureID);
            return memoryStream.ToArray();
        }
        public static byte[] DeSerializeDeSpawnEntity(byte[] data, SubsystemSpawn subsystemSpawn)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int cid = binaryReader.ReadInt32();
            subsystemSpawn.NetDespawn(cid);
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

        public static byte[] SerializeServerInfo(int playerCount, GameMode gameMode)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write((byte)playerCount);
            binaryWriter.Write((byte)gameMode);
            return memoryStream.ToArray();
        }

        public static NetPlayScreen.Connect DeSerializeServerInfo(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            NetPlayScreen.Connect connect = new NetPlayScreen.Connect();
            connect.playerCount = binaryReader.ReadByte();
            connect.gameMode = (GameMode)binaryReader.ReadByte();
            return connect;
        }

        public static byte[] SerializeDropAll(Vector3 vector)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteVector3(binaryWriter,vector);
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
            foreach (PlayerData data in ProjectNet.subsystemPlayers.PlayersData) {
                if (!data.IsMainPlayer) {
                    players.Add(data);
                }
            }
            binaryWriter.Write((byte)players.Count);
            foreach (PlayerData data in players)
            {
                binaryWriter.Write(data.PlayerGUID);
                binaryWriter.Write((byte)data.PlayerIndex);
                binaryWriter.Write(data.CreatureID);
                binaryWriter.Write(data.InventoryID);
                binaryWriter.Write(data.ClothingInventoryID);
                binaryWriter.Write(data.Name);
                binaryWriter.Write((byte)data.PlayerClass);
                binaryWriter.Write(data.CharacterSkinName);
                binaryWriter.Write(data.FirstSpawnTime);
                binaryWriter.Write(data.LastSpawnTime);
                binaryWriter.Write(data.Level);
                WriteVector3(binaryWriter, data.SpawnPosition);
            }
            return memoryStream.ToArray();
        }

        public static void DeSerializePlayerData(byte[] data)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int count = binaryReader.ReadByte();
            for(int i=0;i<count;i++) {
                PlayerData playerData = new PlayerData(ProjectNet.project);
                playerData.PlayerGUID = binaryReader.ReadString();
                playerData.PlayerIndex = binaryReader.ReadByte();
                playerData.CreatureID = binaryReader.ReadInt32();
                playerData.InventoryID = binaryReader.ReadInt32();
                playerData.ClothingInventoryID = binaryReader.ReadInt32();
                playerData.Name = binaryReader.ReadString();
                playerData.NeedResetPosition = false;
                playerData.PlayerClass = (PlayerClass)binaryReader.ReadByte();
                playerData.CharacterSkinName = binaryReader.ReadString();
                playerData.FirstSpawnTime = binaryReader.ReadDouble();
                playerData.SpawnsCount = 1;
                playerData.LastSpawnTime = binaryReader.ReadDouble();
                playerData.Level = binaryReader.ReadSingle();
                playerData.SpawnPosition = ReadVector3(binaryReader);
                playerData.IsMainPlayer = playerData.PlayerGUID == SettingsManager.UserId;
                bool exists = ProjectNet.subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == playerData.PlayerGUID).FirstOrDefault() != null;
                if (!exists) { ProjectNet.subsystemPlayers.AddPlayerData(playerData); }
            }
            if (!ReadyToPlay)
            {
                ProjectNet.project.PlayNet();
                DialogsManager.HideAllDialogs();
                ReadyToPlay = true;
                Package package = new Package(PackageFlag.PlayerMsgList);
                NetWorkClient.SendPackage(package);
            }
        }
        public static void DeSerializeStartFlu(byte[] data,ComponentPlayer componentPlayer)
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


    }
}
