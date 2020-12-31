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
            Hello, SubsystemTerrain, GetPlayer,PlayerInput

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
        public static void WritePoint2(BinaryWriter binaryWriter, Point2 point)
        {
            binaryWriter.Write(point.X);
            binaryWriter.Write(point.Y);
        }
        public static void WriteRay3(BinaryWriter binaryWriter,Ray3 ray3) {
            WriteVector3(binaryWriter,ray3.Position);
            WriteVector3(binaryWriter,ray3.Direction);
        }
        public static Ray3 ReadRay3(BinaryReader binaryReader) {
            Ray3 ray3 = new Ray3(ReadVector3(binaryReader),ReadVector3(binaryReader));
            return ray3;
        }
        public static byte[] SerializePlayerInput(PlayerInput playerInput) {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(playerInput.Aim.HasValue);
            if (playerInput.Aim.HasValue) {
                WriteRay3(binaryWriter,playerInput.Aim.Value);
            }
            WriteVector2(binaryWriter,playerInput.CameraLook);
            WriteVector3(binaryWriter,playerInput.CameraMove);
            WriteVector3(binaryWriter,playerInput.CameraSneakMove);
            binaryWriter.Write(playerInput.Dig.HasValue);
            if(playerInput.Dig.HasValue)
            WriteRay3(binaryWriter, playerInput.Dig.Value);
            binaryWriter.Write(playerInput.Drop);
            binaryWriter.Write(playerInput.EditItem);
            binaryWriter.Write(playerInput.Hit.HasValue);
            if (playerInput.Hit.HasValue) WriteRay3(binaryWriter,playerInput.Hit.Value);
            binaryWriter.Write(playerInput.Interact.HasValue);
            if (playerInput.Interact.HasValue) WriteRay3(binaryWriter, playerInput.Interact.Value);
            binaryWriter.Write(playerInput.Jump);
            binaryWriter.Write(playerInput.Lighting);
            WriteVector2(binaryWriter,playerInput.Look);
            WriteVector3(binaryWriter,playerInput.Move);
            binaryWriter.Write(playerInput.PickBlockType.HasValue);
            if(playerInput.PickBlockType.HasValue)
            WriteRay3(binaryWriter,playerInput.PickBlockType.Value);
            binaryWriter.Write(playerInput.ScrollInventory);
            binaryWriter.Write(playerInput.SelectInventorySlot.HasValue);
            if(playerInput.SelectInventorySlot.HasValue)
            binaryWriter.Write(playerInput.SelectInventorySlot.Value);
            WriteVector3(binaryWriter,playerInput.SneakMove);
            binaryWriter.Write(playerInput.ToggleClothing);
            binaryWriter.Write(playerInput.ToggleCreativeFly);
            binaryWriter.Write(playerInput.ToggleInventory);
            binaryWriter.Write(playerInput.ToggleMount);
            binaryWriter.Write(playerInput.ToggleSneak);
            return memoryStream.ToArray();
        }
        public static PlayerInput DeSerializePlayerInput(byte[] data) {
            PlayerInput playerInput = new PlayerInput();
            MemoryStream memoryStream = new MemoryStream(data);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            bool f = binaryReader.ReadBoolean();
            if (f) playerInput.Aim = ReadRay3(binaryReader);
            playerInput.CameraLook = ReadVector2(binaryReader);
            playerInput.CameraMove = ReadVector3(binaryReader);
            playerInput.CameraSneakMove = ReadVector3(binaryReader);
            f = binaryReader.ReadBoolean();
            if (f) playerInput.Dig = ReadRay3(binaryReader);
            playerInput.Drop = binaryReader.ReadBoolean();
            playerInput.EditItem = binaryReader.ReadBoolean();
            f = binaryReader.ReadBoolean();
            if (f) playerInput.Hit = ReadRay3(binaryReader);
            f = binaryReader.ReadBoolean();
            if (f) playerInput.Interact = ReadRay3(binaryReader);
            playerInput.Jump = binaryReader.ReadBoolean();
            playerInput.Lighting = binaryReader.ReadBoolean();
            playerInput.Look = ReadVector2(binaryReader);
            playerInput.Move = ReadVector3(binaryReader);
            f = binaryReader.ReadBoolean();
            if (f) playerInput.PickBlockType = ReadRay3(binaryReader);
            playerInput.ScrollInventory = binaryReader.ReadInt32();
            f = binaryReader.ReadBoolean();
            if (f) playerInput.SelectInventorySlot = binaryReader.ReadInt32();
            playerInput.SneakMove = ReadVector3(binaryReader);
            playerInput.ToggleClothing = binaryReader.ReadBoolean();
            playerInput.ToggleCreativeFly = binaryReader.ReadBoolean();
            playerInput.ToggleInventory = binaryReader.ReadBoolean();
            playerInput.ToggleMount = binaryReader.ReadBoolean();
            playerInput.ToggleSneak = binaryReader.ReadBoolean();
            return playerInput;
        }
    }
}
