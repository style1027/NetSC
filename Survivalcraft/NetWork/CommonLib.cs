using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Engine;
using System.Collections.Generic;
using GameEntitySystem;
using System.Xml.Linq;
namespace Game.NetWork
{
    public static class CommonLib
    {
        public static NetWorkServer NetWorkServer = new NetWorkServer();
        public static NetWorkClient NetWorkClient = new NetWorkClient();
        public static bool ReadyToPlay = false;
        public static string IP = "127.0.0.1";
        public enum PackageFlag {
            Hello, SubsystemTerrain, GetPlayer, PlayerInput,PlayerDig,LoadChunkBlocks

        }
        public static byte[] Serialize(Package package) {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            package.packageHeader.Serialize(ref binaryWriter, out long SizePos);
            package.packageData.Serialize(ref binaryWriter, out long Size);
            binaryWriter.Seek((int)SizePos, SeekOrigin.Begin);
            binaryWriter.Write((int)Size);
            return memoryStream.ToArray();
        }
        public static string GetNowProject(Project project) {
            XElement xElement = new XElement("Project");
            project.Save().Save(xElement);
            return xElement.ToString();
        }
        public static void WriteVector3(BinaryWriter binaryWriter, Vector3 vector) {
            binaryWriter.Write(vector.X);
            binaryWriter.Write(vector.Y);
            binaryWriter.Write(vector.Z);
        }
        public static Vector3 ReadVector3(BinaryReader binaryReader) {
            Vector3 vector = Vector3.Zero;
            vector.X = binaryReader.ReadSingle();
            vector.Y = binaryReader.ReadSingle();
            vector.Z = binaryReader.ReadSingle();
            return vector;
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
        public static Point2 ReadPoint2(BinaryReader binaryReader) {
            Point2 point = Point2.Zero;
            point.X = binaryReader.ReadInt32();
            point.Y = binaryReader.ReadInt32();
            return point;
        }
        public static void WriteQuaternion(BinaryWriter binaryWriter, Quaternion quaternion) {
            binaryWriter.Write(quaternion.X);
            binaryWriter.Write(quaternion.Y);
            binaryWriter.Write(quaternion.Z);
            binaryWriter.Write(quaternion.W);
        }
        public static Quaternion ReadQuaternion(BinaryReader binaryReader) {
            return new Quaternion(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
        }
        public static void WritePoint2(BinaryWriter binaryWriter, Point2 point)
        {
            binaryWriter.Write(point.X);
            binaryWriter.Write(point.Y);
        }
        public static void WriteRay3(BinaryWriter binaryWriter, Ray3 ray3) {
            WriteVector3(binaryWriter, ray3.Position);
            WriteVector3(binaryWriter, ray3.Direction);
        }
        public static Ray3 ReadRay3(BinaryReader binaryReader) {
            Ray3 ray3 = new Ray3(ReadVector3(binaryReader), ReadVector3(binaryReader));
            return ray3;
        }
        public static void WriteCellFace(BinaryWriter binaryWriter, CellFace cellFace) {
            binaryWriter.Write(cellFace.X);
            binaryWriter.Write(cellFace.Y);
            binaryWriter.Write(cellFace.Z);
            binaryWriter.Write(cellFace.Face);
        }
        public static CellFace ReadCellFace(BinaryReader binaryReader) {
            return new CellFace(binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32(), binaryReader.ReadInt32());
        }
        public static void WriteTerrainRayCast(BinaryWriter binaryWriter, TerrainRaycastResult terrainRaycastResult) {
            WriteCellFace(binaryWriter, terrainRaycastResult.CellFace);
            WriteVector3(binaryWriter, terrainRaycastResult.Ray.Position);
            WriteVector3(binaryWriter, terrainRaycastResult.Ray.Direction);
            binaryWriter.Write(terrainRaycastResult.CollisionBoxIndex);
            binaryWriter.Write(terrainRaycastResult.Distance);
            binaryWriter.Write(terrainRaycastResult.Value);
        }
        public static TerrainRaycastResult ReadTerrainRayCast(BinaryReader binaryReader) {
            return new TerrainRaycastResult() { CellFace = ReadCellFace(binaryReader), Ray = new Ray3() { Position = ReadVector3(binaryReader), Direction = ReadVector3(binaryReader) }, CollisionBoxIndex = binaryReader.ReadInt32(), Distance = binaryReader.ReadSingle(), Value = binaryReader.ReadInt32() };

        }
        public static byte[] SerializePlayerInput(ComponentPlayer player) {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            WriteQuaternion(binaryWriter, player.ComponentBody.Rotation);
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookAngles);
            WriteVector2(binaryWriter, player.ComponentLocomotion.LookOrder);
            binaryWriter.Write(player.ComponentLocomotion.LookSpeed);
            binaryWriter.Write(player.ComponentLocomotion.WalkOrder.HasValue);
            if (player.ComponentLocomotion.WalkOrder.HasValue)
                WriteVector2(binaryWriter, player.ComponentLocomotion.WalkOrder.Value);
            binaryWriter.Write(player.ComponentLocomotion.WalkSpeed);
            binaryWriter.Write(player.ComponentLocomotion.TurnSpeed);
            WriteVector2(binaryWriter,player.ComponentLocomotion.TurnOrder);
            binaryWriter.Write(player.ComponentLocomotion.LadderValue.HasValue);
            if (player.ComponentLocomotion.LadderValue.HasValue) binaryWriter.Write(player.ComponentLocomotion.LadderValue.Value);               
            binaryWriter.Write(player.ComponentBody.IsSneaking);
            WriteVector3(binaryWriter,player.ComponentBody.Velocity);
            WriteVector3(binaryWriter,player.ComponentBody.Matrix.Right);
            binaryWriter.Write(player.ComponentInput.PlayerInput.SelectInventorySlot.HasValue);
            if (player.ComponentInput.PlayerInput.SelectInventorySlot.HasValue) binaryWriter.Write(player.ComponentInput.PlayerInput.SelectInventorySlot.Value);

            return memoryStream.ToArray();
        }
        public static PlayerInput DeSerializePlayerInput(byte[] data, ComponentPlayer player) {
            PlayerInput playerInput = new PlayerInput();
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            player.ComponentBody.Rotation = ReadQuaternion(binaryReader);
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
            player.ComponentBody.m_cachedMatrix.Right = ReadVector3(binaryReader);
            if (binaryReader.ReadBoolean()) player.ComponentInput.m_playerInput.SelectInventorySlot = binaryReader.ReadInt32();
            else player.ComponentInput.m_playerInput.SelectInventorySlot = null;
            return playerInput;
        }
        public static byte[] SerializeTerrainChunk(TerrainChunk chunk)
        {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(chunk.Coords.X);
            binaryWriter.Write(chunk.Coords.Y);
            for (int i=0;i<65535;i++) {
                binaryWriter.Write(chunk.Cells[i]);
            }
            for (int i=0;i<256;i++) {
                binaryWriter.Write(chunk.Shafts[i]);
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeTerrainChunk(byte[] data , SubsystemTerrain subsystemTerrain,SubsystemSky subsystemSky)
        {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Point2 point = new Point2(binaryReader.ReadInt32(), binaryReader.ReadInt32());
            TerrainChunk terrainChunk = new TerrainChunk(new Terrain(), point.X,point.Y);
            for (int i = 0; i < 65535; i++)
            {
                terrainChunk.Cells[i] = binaryReader.ReadInt32();
            }
            for (int i = 0; i < 256; i++)
            {
                terrainChunk.Shafts[i] = binaryReader.ReadInt32();
            }
            subsystemTerrain.Terrain.SetChunkAtCoords(point.X,point.Y, terrainChunk);
            terrainChunk.ThreadState = TerrainChunkState.InvalidLight;
            subsystemTerrain.TerrainUpdater.SendReceiveChunkStatesThread();
            subsystemTerrain.TerrainUpdater.SendReceiveChunkStates();
        }


        public static byte[] SerializeDig(ComponentPlayer player,TerrainRaycastResult terrainRaycastResult) {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(player.ComponentMiner.m_lastDigFrameIndex);
            binaryWriter.Write(player.ComponentMiner.DigCellFace.HasValue);
            if (player.ComponentMiner.DigCellFace.HasValue) WriteCellFace(binaryWriter,player.ComponentMiner.DigCellFace.Value);
            binaryWriter.Write(player.ComponentMiner.m_digStartTime);
            binaryWriter.Write(player.ComponentMiner.PokingPhase);
            WriteTerrainRayCast(binaryWriter, terrainRaycastResult);
            binaryWriter.Write(player.ComponentMiner.DigProgress);
            binaryWriter.Write(player.ComponentInput.PlayerInput.Dig.HasValue);
            if (player.ComponentInput.PlayerInput.Dig.HasValue) {
                WriteRay3(binaryWriter,player.ComponentInput.PlayerInput.Dig.Value);
            }
            return memoryStream.ToArray();
        }
        public static void DeSerializeDig(byte[] data,ComponentMiner componentMiner) {
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            componentMiner.m_lastDigFrameIndex = binaryReader.ReadInt32();
            if (binaryReader.ReadBoolean()) componentMiner.DigCellFace = ReadCellFace(binaryReader);
            else componentMiner.DigCellFace = null;
            componentMiner.m_digStartTime = binaryReader.ReadDouble();
            componentMiner.PokingPhase = binaryReader.ReadSingle();
            componentMiner.Dig(ReadTerrainRayCast(binaryReader));
            componentMiner.m_digProgress = binaryReader.ReadSingle();
            if (binaryReader.ReadBoolean()) componentMiner.ComponentPlayer.ComponentInput.m_playerInput.Dig = ReadRay3(binaryReader);
            else componentMiner.ComponentPlayer.ComponentInput.m_playerInput.Dig = null;
        }

    }
}
