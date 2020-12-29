using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Engine;

namespace Game.NetWork
{
    public static class CommonLib
    {
        public static NetWorkServer NetWorkServer = new NetWorkServer();
        public static NetWorkClient NetWorkClient = new NetWorkClient();
        public static string IP = "127.0.0.1";
        public static int PackageSize()
        {
            Package p = new Package();
            byte[] b;
            Serialize(p, out b);
            return b.Length;
        }

        // 序列化数据包
        public static bool Serialize(object obj, out byte[] result)
        {
            Package package = (Package)obj;
            if (package.msg == null) package.msg = "";
            bool ret = false;
            result = null;
            try
            {
                MemoryStream ms = new MemoryStream();
                BinaryWriter binaryWriter = new BinaryWriter(ms);
                binaryWriter.Write(package.id);
                binaryWriter.Write(package.position.X);
                binaryWriter.Write(package.position.Y);
                binaryWriter.Write(package.position.Z);
                binaryWriter.Write(package.msg);
                result = ms.ToArray();
                ret = true;
            }
            catch (Exception e)
            {
                ret = false;
                Log.Information(e.Message);
            }

            return ret;
        }

        // 反序列化数据包
        public static bool Deserialize(byte[] data, out object result)
        {
            bool ret = false;
            Package package = new Package();
            result = package;
            try
            {
                BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
                package.id = binaryReader.ReadInt32();
                package.position.X = binaryReader.ReadSingle();
                package.position.Y = binaryReader.ReadSingle();
                package.position.Z = binaryReader.ReadSingle();
                package.msg = binaryReader.ReadString();
                ret = true;
            }
            catch (Exception e)
            {
                ret = false;
                Log.Information(e.Message);
            }
            return ret;
        }

    }
}
