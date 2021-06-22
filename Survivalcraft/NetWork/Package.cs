using System;
using Engine;
using System.Collections.Generic;
using LiteNetLib.Utils;
using System.IO;
using LiteNetLib;
using Engine.Graphics;
using Engine.Media;
namespace Game.NetWork
{
    public class Package
    {
        public PackageFlag Flag;
        public Client FromClient;
        public Client Avoid;
        public Client SendTo;
        public byte FromClientID => FromClient != null ? FromClient.ID : (byte)0;
        public string Guid => FromClient != null ? FromClient.GUID : SettingsManager.UserId;
        public NetDataReader Reader;
        public NetDataWriter Writer;
        public DeliveryMethod DeliveryMethod;
        public bool SendToNoReady = false;

        public int PackageSize { get { return Writer == null ? (Reader == null ? 0 : Reader.RawDataSize) : Writer.Data.Length; } }
        //创建包的构造
        public Package(PackageFlag flag)
        {
            Flag = flag;
            Writer = new NetDataWriter();
            Writer.Put((byte)Flag);
            Writer.Put(FromClientID);
        }
        //解包的构造
        public Package(Client sender, NetDataReader reader)
        {
            FromClient = sender;
            Flag = (PackageFlag)reader.GetByte();
        }
        /// <summary>
        /// 生成发送包
        /// </summary>
        /// <returns></returns>
        public NetDataWriter Serialize()
        {
            return Writer;
        }
        /// <summary>
        /// 解码数据包
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="reader"></param>
        /// <returns></returns>
        public static Package DeSerialize(Client sender, NetDataReader reader)
        {
            Package package = new Package(sender, reader);
            return package;
        }

        public T GetEnum<T>()
        {
            return (T)(object)(int)ReadByte();
        }
        public void WriteEnum<T>(T t)
        {
            WriteByte((byte)(int)(object)t);
        }
        public void WriteUshort(ushort num) {
            Writer.Put(num);
        }
        public ushort ReadUshort() {
            return Reader.GetUShort();
        }
        public void WriteByte(byte b) {
            Writer.Put(b);
        }
        public byte ReadByte() {
            return Reader.GetByte();
        }
        public void WriteBytes(byte[] b)
        {
            WriteInt(b.Length);
            for (int i=0;i<b.Length;i++) {
                Writer.Put(b[i]);
            }
        }
        public byte[] ReadBytes()
        {
            int len = ReadInt();
            byte[] b = new byte[len];
            for (int i=0;i<len;i++) {
                b[i] = ReadByte();
            }
            return b;
        }
        public void WriteBool(bool f) {
            Writer.Put(f);
        }
        public bool ReadBool() {
            return Reader.GetBool();
        }
        public void WriteInt16(short num) {
            Writer.Put(num);
        }
        public short ReadInt16() {
            return Reader.GetShort();
        }
        public void WriteInt(int num) {
            Writer.Put(num);
        }
        public void WriteFloat(float f) {
            Writer.Put(f);
        }
        public float ReadFloat() {
            return Reader.GetFloat();
        }
        public int ReadInt() {
            return Reader.GetInt();
        }
        public void WriteDouble(double f) {
            Writer.Put(f);
        }
        public uint ReadUInt()
        {
            return Reader.GetUInt();
        }
        public void WriteUInt(uint f)
        {
            Writer.Put(f);
        }
        public double ReadDouble() {
            return Reader.GetDouble();
        }
        public void WriteString(string str) {
            Writer.Put(str);
        }
        public void WriteIntNullable(int? num)
        {
            WriteBool(num.HasValue);
            if (num.HasValue)
            {
                WriteInt(num.Value);
            }
        }
        public int? ReadIntNullable()
        {
            if (ReadBool())
            {
                return ReadInt();
            }
            return null;
        }
        public string ReadString() {
            return Reader.GetString();
        }

        public void WriteSmallFloat(float f)
        {
           WriteInt16((short)(f * 32768f));
        }
        public float ReadSmallFloat()
        {
            return ReadInt16() / 32768f;
        }
        public void WriteNormalizedVector2(Vector2 vector)
        {
            WriteVector2(vector);
        }
        public Vector2 ReadNormalizedVector2()
        {
            return ReadVector2();
        }
        public void WriteNormalizedVector3(Vector3 vector)
        {
            WriteVector3(vector);
        }
        public Vector3 ReadNormalizedVector3()
        {
            return ReadVector3();
        }
        public void WriteVector2(Vector2 vector)
        {
            WriteFloat(vector.X);
            WriteFloat(vector.Y);
        }
        public Vector2 ReadVector2()
        {
            Vector2 vector = Vector2.Zero;
            vector.X = ReadFloat();
            vector.Y = ReadFloat();
            return vector;
        }
        public void WriteVector3(Vector3 vector)
        {
            WriteFloat(vector.X);
            WriteFloat(vector.Y);
            WriteFloat(vector.Z);
        }
        public Vector3 ReadVector3()
        {
            Vector3 vector = Vector3.Zero;
            vector.X = ReadFloat();
            vector.Y = ReadFloat();
            vector.Z = ReadFloat();
            return vector;
        }
        public void WriteVector3Nullable(Vector3? vector)
        {
            WriteBool(vector.HasValue);
            if (vector.HasValue)
            {
                WriteFloat(vector.Value.X);
                WriteFloat(vector.Value.Y);
                WriteFloat(vector.Value.Z);
            }
        }
        public Vector3? ReadVector3Nullable()
        {
            if (ReadBool())
            {
                return new Vector3(ReadFloat(), ReadFloat(), ReadFloat());
            }
            return null;
        }
        public void WritePoint2(Point2 point)
        {
            WriteInt(point.X);
            WriteInt(point.Y);
        }
        public Point2 ReadPoint2()
        {
            Point2 point = Point2.Zero;
            point.X = ReadInt();
            point.Y = ReadInt();
            return point;
        }
        public void WritePoint3(Point3 point)
        {
            WriteInt(point.X);
            WriteInt(point.Y);
            WriteInt(point.Z);
        }

        public Point3 ReadPoint3()
        {
            Point3 point = Point3.Zero;
            point.X = ReadInt();
            point.Y = ReadInt();
            point.Z = ReadInt();
            return point;
        }
        public void WriteQuaternion(Quaternion quaternion)
        {
            WriteSmallFloat(quaternion.X);
            WriteSmallFloat(quaternion.Y);
            WriteSmallFloat(quaternion.Z);
        }
        public Quaternion ReadQuaternion()
        {
            float x = ReadSmallFloat();
            float y = ReadSmallFloat();
            float z = ReadSmallFloat();
            return new Quaternion(x, y, z, MathUtils.Sqrt(1 - x * x - y * y - z * z));
        }
        public void WriteRay3(Ray3 ray3)
        {
            WriteVector3(ray3.Position);
            WriteNormalizedVector3(ray3.Direction);
        }
        public Ray3 ReadRay3()
        {
            return new Ray3(ReadVector3(), ReadNormalizedVector3());
        }
        public void WriteCellFace(CellFace cellFace)
        {
            WriteInt(cellFace.X);
            WriteInt(cellFace.Y);
            WriteInt(cellFace.Z);
            WriteByte((byte)cellFace.Face);
        }
        public CellFace ReadCellFace()
        {
            return new CellFace(Reader.GetInt(), Reader.GetInt(), Reader.GetInt(), Reader.GetByte());
        }

        public void WriteTerrainRayCast(TerrainRaycastResult terrainRaycastResult)
        {
            WriteCellFace(terrainRaycastResult.CellFace);
            WriteRay3(terrainRaycastResult.Ray);
            WriteInt(terrainRaycastResult.CollisionBoxIndex);
            WriteFloat(terrainRaycastResult.Distance);
            WriteInt(terrainRaycastResult.Value);
        }
        public TerrainRaycastResult ReadTerrainRayCast()
        {
            return new TerrainRaycastResult()
            {
                CellFace = ReadCellFace(),
                Ray = ReadRay3(),
                CollisionBoxIndex =ReadInt(),
                Distance = ReadFloat(),
                Value = ReadInt()
            };
        }
        public void WriteBlockPlaceMentData( BlockPlacementData blockPlacementData)
        {
            WriteCellFace(blockPlacementData.CellFace);
            WriteInt(blockPlacementData.Value);
        }
        public BlockPlacementData ReadBlockPlaceMentData()
        {
            return new BlockPlacementData() { CellFace = ReadCellFace(), Value = ReadInt()};
        }


        public void WriteTerrainChunk(TerrainChunk chunk)
        {
            for (int i = 0; i < 65535; i++)
            {
                WriteInt(chunk.Cells[i]);
            }
            for (int i = 0; i < 256; i++)
            {
                WriteInt(chunk.Shafts[i]);
            }
        }
        public void ReadTerrainChunk(TerrainChunk terrainChunk)
        {
            for (int i = 0; i < 65535; i++)
            {
                terrainChunk.SetCellValueFast(i, ReadInt());
            }
            for (int i = 0; i < 256; i++)
            {
                terrainChunk.Shafts[i] = ReadInt();
            }
            terrainChunk.IsLoaded = true;
        }

        public void WriteCellFaceNullable(CellFace? cellFace) {
            WriteBool(cellFace.HasValue);
            WriteCellFace(cellFace.Value);
        }
        public CellFace? ReadCellFaceNullable() {
            if (ReadBool()) {
                return ReadCellFace();
            }
            return null;
        }
        public void WriteRenderTarget2D(RenderTarget2D render) {
            using (MemoryStream stream = new MemoryStream()) {
                Image image = new Image(render.Width, render.Height);
                render.GetData(image.Pixels, 0, new Rectangle(0, 0, render.Width, render.Height));
                Image.Save(image, stream, ImageFileFormat.Bmp, true);
                WriteBytes(stream.ToArray());
            }
        }
        public RenderTarget2D ReadRenderTarget2D()
        {
            using (MemoryStream stream = new MemoryStream(ReadBytes())) {
                Image image = Image.Load(stream,ImageFileFormat.Bmp);
                RenderTarget2D texture2D = RenderTarget2D.Load(image);
                return texture2D;
            }
        }

        public void WriteColor(Color color)
        {
            binaryWriter.Write(color.R);
            binaryWriter.Write(color.G);
            binaryWriter.Write(color.B);
            binaryWriter.Write(color.A);
        }
        public Color ReadColor()
        {
            return new Color(ReadByte(),ReadByte(), ReadByte(), ReadByte());
        }



        public static Package MakePackage(Client sender, LiteNetLib.Utils.NetDataReader reader)
        {
            var f = (PackageFlag)reader.GetByte();
            var data = reader.GetRemainingBytes();
            return new Package(f, data, sender);
        }
    }
}
