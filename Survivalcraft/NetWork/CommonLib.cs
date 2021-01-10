using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Engine;
using System.Collections.Generic;
using GameEntitySystem;
using System.Xml.Linq;
using System.IO.Compression;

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
        public enum PackageFlag
        {
            Hello, SubsystemTerrain, GetPlayer, PlayerInput, PlayerDig, LoadChunkBlocks, Place, ActiveSlotIndexChange,
            PlayerInventoryChange, EntityInventoryChange, InventoryAdd, InventoryRemove, InventoryDropAll, InventoryDropItem,
            Pickable, PickableRemove, PlayerMsg, PlayerMsgList, ComponentBody, AddBody, RemoveBody, PlayerUse, PlayerHit, SpawnEntity, DeSpawnEntity,
            SubsystemGrass, SubsystemPlantUpdate, SubsystemPlantOnPoll, PlayerAim, MakeLightningStrike, ServerInfo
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
            binaryWriter.Write(CommonLib.MType == 1);
            if (CommonLib.MType == 1) binaryWriter.Write(subsystemTimeOfDay.TimeOfDayOffset);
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
                    Log.Information("load chunk:" + terrainChunk.Origin.ToString());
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
            Log.Information("load chunk:" + terrainChunk.Origin.ToString());
        }
        public static byte[] SerializeDig(ComponentPlayer player, TerrainRaycastResult terrainRaycastResult, bool finished = false)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(player.ComponentMiner.m_lastDigFrameIndex);
            binaryWriter.Write(player.ComponentMiner.DigCellFace.HasValue);
            if (player.ComponentMiner.DigCellFace.HasValue) WriteCellFace(binaryWriter, player.ComponentMiner.DigCellFace.Value);
            binaryWriter.Write(player.ComponentMiner.m_digStartTime);
            binaryWriter.Write(player.ComponentMiner.PokingPhase);
            if (!finished) binaryWriter.Write(player.ComponentMiner.DigProgress);
            else binaryWriter.Write(1.1f);
            binaryWriter.Write(player.ComponentInput.PlayerInput.Dig.HasValue);
            if (player.ComponentInput.PlayerInput.Dig.HasValue)
            {
                WriteRay3(binaryWriter, player.ComponentInput.PlayerInput.Dig.Value);
            }
            WriteTerrainRayCast(binaryWriter, terrainRaycastResult);
            return memoryStream.ToArray();
        }
        public static void DeSerializeDig(byte[] data, ComponentMiner componentMiner)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            componentMiner.m_lastDigFrameIndex = binaryReader.ReadInt32();
            if (binaryReader.ReadBoolean()) componentMiner.DigCellFace = ReadCellFace(binaryReader);
            else componentMiner.DigCellFace = null;
            componentMiner.m_digStartTime = binaryReader.ReadDouble();
            componentMiner.PokingPhase = binaryReader.ReadSingle();
            componentMiner.m_digProgress = binaryReader.ReadSingle();
            if (binaryReader.ReadBoolean()) componentMiner.ComponentPlayer.ComponentInput.m_playerInput.Dig = ReadRay3(binaryReader);
            else componentMiner.ComponentPlayer.ComponentInput.m_playerInput.Dig = null;
            componentMiner.NetDig(ReadTerrainRayCast(binaryReader), componentMiner.m_digProgress);
        }
        public static byte[] SerializePlace(BlockPlacementData blockPlacementData, int blockvalue)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteBlockPlaceMentData(binaryWriter, blockPlacementData);
            return memoryStream.ToArray();
        }
        public static void DeSerializePlace(byte[] data, SubsystemTerrain subsystemTerrain, SubsystemAudio subsystemAudio)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            BlockPlacementData blockPlacementData = ReadBlockPlaceMentData(binaryReader);
            Point3 point = CellFace.FaceToPoint3(blockPlacementData.CellFace.Face);
            int num2 = blockPlacementData.CellFace.X + point.X;
            int num3 = blockPlacementData.CellFace.Y + point.Y;
            int num4 = blockPlacementData.CellFace.Z + point.Z;
            subsystemTerrain.DestroyCell(0, num2, num3, num4, blockPlacementData.Value, noDrop: false, noParticleSystem: false);
            subsystemAudio.PlaySound("Audio/BlockPlaced", 1f, 0f, new Vector3(blockPlacementData.CellFace.X, blockPlacementData.CellFace.Y, blockPlacementData.CellFace.Z), 5f, autoDelay: false);
        }

        //发生操作数据包
        public static void SendOpratePackage(byte[] data, PackageFlag flag)
        {
            Package package = new Package(flag);
            package.Data = data;
            if (NetWorkClient._connected) NetWorkClient.SendPackage(package);
            else if (NetWorkServer.isServer) NetWorkServer.SendPackage(package);

        }
        public static byte[] SerializeInventoryAdd(int slotIndex, int value, int count, bool isPlayer = true, Point3 point = default)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(isPlayer);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(value);
            binaryWriter.Write(count);
            WritePoint3(binaryWriter, point);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInventoryAdd(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool isPlayer = binaryReader.ReadBoolean();
            int slotindex = binaryReader.ReadInt32();
            int value = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            Point3 point = ReadPoint3(binaryReader);
            if (isPlayer)
            {
                componentPlayer.ComponentMiner.Inventory.AddNetSlotItems(slotindex, value, count);
            }
            else
            {
                ComponentBlockEntity componentBlockEntity = componentPlayer.Project.FindSubsystem<SubsystemBlockEntities>().GetBlockEntity(point.X, point.Y, point.Z);
                if (componentBlockEntity != null)
                {
                    ComponentInventoryBase componentInventory = componentBlockEntity.Entity.FindComponent<ComponentInventoryBase>();
                    if (componentInventory != null)
                    {
                        componentInventory.AddNetSlotItems(slotindex, value, count);
                    }
                }
            }
        }
        public static byte[] SerializeInventoryRemove(int slotIndex, int count, bool isPlayer = true, Point3 point = default)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(isPlayer);
            binaryWriter.Write(slotIndex);
            binaryWriter.Write(count);
            WritePoint3(binaryWriter, point);
            return memoryStream.ToArray();
        }
        public static void DeSerializeInventoryRemove(byte[] data, ComponentPlayer componentPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool isPlayer = binaryReader.ReadBoolean();
            int slotindex = binaryReader.ReadInt32();
            int count = binaryReader.ReadInt32();
            Point3 point = ReadPoint3(binaryReader);
            if (isPlayer)
            {
                componentPlayer.ComponentMiner.Inventory.RemoveNetSlotItems(slotindex, count);
            }
            else
            {
                ComponentBlockEntity componentBlockEntity = componentPlayer.Project.FindSubsystem<SubsystemBlockEntities>().GetBlockEntity(point.X, point.Y, point.Z);
                if (componentBlockEntity != null)
                {
                    ComponentInventoryBase componentInventory = componentBlockEntity.Entity.FindComponent<ComponentInventoryBase>();
                    if (componentInventory != null)
                    {
                        componentInventory.RemoveNetSlotItems(slotindex, count);
                    }
                }
            }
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
            binaryWriter.Write(componentCreature.ComponentHealth.Health);
            binaryWriter.Write(componentCreature.ComponentHealth.netItems.Count);
            foreach (ComponentHealth.NetItem netItem in componentCreature.ComponentHealth.netItems)
            {
                binaryWriter.Write(netItem.amount);
                binaryWriter.Write(netItem.cid);
                if (!string.IsNullOrEmpty(netItem.msg)) binaryWriter.Write(netItem.msg);
                else binaryWriter.Write("");
            }
            componentCreature.ComponentHealth.netItems.Clear();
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
                componentCreature.ComponentHealth.Health = binaryReader.ReadSingle();
                int count = binaryReader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    float amount = binaryReader.ReadSingle();
                    int cid = binaryReader.ReadInt32();
                    string msg = binaryReader.ReadString();
                    ComponentCreature attack = null;
                    if (cid != 0)
                    {
                        attack = subsystemCreatureSpawn.FindBodyByCreatureID(cid);
                        componentCreature.ComponentHealth.NetInjure(amount, attack, msg);
                    }
                }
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
        public static byte[] SerializePlayerHit(int CreatureID, Vector3 hitPoint, Vector3 hitDirection)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(CreatureID);
            WriteVector3(binaryWriter, hitPoint);
            WriteVector3(binaryWriter, hitDirection);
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



        public static byte[] DeSerializePlayerHit(byte[] data, ComponentPlayer componentPlayer, SubsystemBodies subsystemBodies)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            int cid = binaryReader.ReadInt32();
            ComponentBody componentBody = subsystemBodies.FindBodyByCreatureID(cid);
            if (componentBody != null)
            {
                componentPlayer.ComponentMiner.NetHit(componentBody, ReadVector3(binaryReader), ReadVector3(binaryReader));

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


        public static byte[] SerializePlayerData(PlayerData playerData, bool exists)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(exists);
            binaryWriter.Write(playerData.PlayerGUID);
            binaryWriter.Write(playerData.PlayerIndex);
            binaryWriter.Write(playerData.Name);
            binaryWriter.Write((int)playerData.PlayerClass);
            binaryWriter.Write(playerData.CharacterSkinName);
            binaryWriter.Write(playerData.FirstSpawnTime);
            binaryWriter.Write(playerData.LastSpawnTime);
            binaryWriter.Write(playerData.Level);
            WriteVector3(binaryWriter, playerData.SpawnPosition);
            return memoryStream.ToArray();
        }

        public static void DeSerializePlayerData(byte[] data, ProjectNet project, bool isMainPlayer)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            PlayerData playerData = new PlayerData(project);
            bool exists = binaryReader.ReadBoolean();
            playerData.PlayerGUID = binaryReader.ReadString();
            playerData.PlayerIndex = binaryReader.ReadInt32();
            playerData.Name = binaryReader.ReadString();
            playerData.PlayerClass = (PlayerClass)binaryReader.ReadInt32();
            playerData.CharacterSkinName = binaryReader.ReadString();
            playerData.FirstSpawnTime = binaryReader.ReadDouble();
            playerData.SpawnsCount = 1;
            playerData.LastSpawnTime = binaryReader.ReadDouble();
            playerData.Level = binaryReader.ReadSingle();
            playerData.SpawnPosition = ReadVector3(binaryReader);
            playerData.IsMainPlayer = playerData.PlayerGUID == SettingsManager.UserId;
            if (MType == 2)
            {
                SubsystemPlayers subsystemPlayers = project.FindSubsystem<SubsystemPlayers>();
                if (!ReadyToPlay)
                {
                    project.PlayNet();
                    if (!exists)subsystemPlayers.AddPlayerData(playerData);
                    DialogsManager.HideAllDialogs();
                }
                else {
                    subsystemPlayers.AddPlayerData(playerData);
                }
                ReadyToPlay = true;
            }
        }

    }
}
