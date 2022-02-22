using System.IO;
using Engine;
using System;
using System.Xml.Linq;

namespace Game.NetWork
{
    public class PackageStreamWriter : BinaryWriter
    {
        public ProjectNet Project;
        public bool IsServer;
        public PackageStreamWriter() : base(new MemoryStream())
        {

        }

        public byte[] Data()
        {
            BaseStream.Seek(0, SeekOrigin.Begin);
            return CommonLib.Compress(BaseStream);
        }
        public void Write(Vector4 vector)
        {
            Write(vector.X);
            Write(vector.Y);
            Write(vector.Z);
            Write(vector.W);
        }

        public void Write(Vector3 vector)
        {
            Write(vector.X);
            Write(vector.Y);
            Write(vector.Z);
        }
        public void Write(Vector2 vector)
        {
            Write(vector.X);
            Write(vector.Y);
        }

        public void Write(Guid guid)
        {
            byte[] data = guid.ToByteArray();
            Write((byte)data.Length);
            Write(data);
        }
        public void Write(Point3 point)
        {
            Write(point.X);
            Write(point.Y);
            Write(point.Z);
        }
        public void Write(Point2 point)
        {
            Write(point.X);
            Write(point.Y);
        }
        public void Write(Quaternion quaternion)
        {
            Write(quaternion.X);
            Write(quaternion.Y);
            Write(quaternion.Z);
            Write(quaternion.W);
        }
        public void Write(TemplatesDatabase.ValuesDictionary vd)
        {
            var elem = new XElement("Values");
            vd.Save(elem);
            string str = XmlUtilities.XmlUtils.SaveXmlToString(elem, true);
            Write(str);
        }
        public void Write(PlayerData playerData)
        {
            TemplatesDatabase.ValuesDictionary vd = new TemplatesDatabase.ValuesDictionary();
            playerData.Save(vd);
            Write(vd);
        }
        public void WriteEnum<T>(T obj) where T : struct
        {
            byte b = Convert.ToByte(obj);
            Write(b);
        }
    }
}

