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
        public TemplatesDatabase.ValuesDictionary ReadValuesDictionary()
        {
            string str = ReadString();
            var dict = new TemplatesDatabase.ValuesDictionary();
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(str, true);
            dict.ApplyOverrides(elem);
            return dict;
        }
        public PlayerData ReadPlayerData()
        {
            var vd = ReadValuesDictionary();
            PlayerData playerData = new PlayerData(Project);
            playerData.Load(vd);
            return playerData;
        }
        public T ReadEnum<T>() where T : struct
        {
            return (T)Enum.ToObject(typeof(T), (int)ReadByte());
        }
    }
}
