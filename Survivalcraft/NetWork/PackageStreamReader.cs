using System.IO;
using Engine;
using System;

namespace Game.NetWork
{
    public class PackageStreamReader : BinaryReader
    {
        public ProjectNet Project;
        public Client FromClient;
        public bool IsServer;
        public NetNode SocketNode { get; set; }

        public PackageStreamReader(byte[] CompressedData) : base(new MemoryStream(CommonLib.Decompress(CompressedData)))
        {
        }
        public Vector4 ReadVector4()
        {
            return new Vector4(ReadSingle(), ReadSingle(), ReadSingle(), ReadSingle());
        }
        public Vector3 ReadVector3()
        {
            return new Vector3(ReadSingle(), ReadSingle(), ReadSingle());
        }
        public Vector2 ReadVector2()
        {
            return new Vector2(ReadSingle(), ReadSingle());
        }

        public Guid ReadGuid()
        {
            byte len = ReadByte();
            return new Guid(ReadBytes(len));
        }
        public Point3 ReadPoint3()
        {
            return new Point3(ReadInt32(), ReadInt32(), ReadInt32());
        }
        public Point2 ReadPoint2()
        {
            return new Point2(ReadInt32(), ReadInt32());
        }
        public Quaternion ReadQuaternion()
        {
            return new Quaternion(ReadSingle(), ReadSingle(), ReadSingle(), ReadSingle());
        }
        public void ReadTerrainChunk(TerrainChunk chunk)
        {
            for (int i = 0; i < chunk.Shafts.Length; i++)
            {
                chunk.Shafts[i] = ReadInt32();
            }
            for (int i = 0; i < chunk.Cells.Length; i++)
            {
                chunk.Cells[i] = ReadInt32();
            }

        }
    }
}
