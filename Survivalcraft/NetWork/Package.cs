using System;
using Engine;
using System.Collections.Generic;
using System.IO;
namespace Game.NetWork
{
    public class Package {
        public PackageHeader packageHeader=new PackageHeader();
        public PackageData packageData=new PackageData();
        public Vector3 vector { get {return packageData.vector3; }set { packageData.vector3 = value; } }
        public string Guid { get { return packageData.GUID; }set { packageData.GUID = value; } }
        public Point3 point { get { return packageData.point3; }set { packageData.point3 = value; } }
        public byte[] Data { get { return packageData.data; } set { packageData.data = value; } }
        public Package() {
            packageHeader.Flag = default;

        }
        public Package(CommonLib.PackageFlag flag) {
            packageHeader.Flag = flag;
        }
        public bool MatchFlag(CommonLib.PackageFlag flag) {
            if (flag == packageHeader.Flag) return true;
            return false;
        }
    }
    public class PackageHeader {//数据包头部
        public CommonLib.PackageFlag Flag;//标识
        public int PackageSize = 0;//数据包的大小
        public void Serialize(ref BinaryWriter binaryWriter,out long sizepos)
        {
            binaryWriter.Write((int)Flag);
            sizepos = binaryWriter.BaseStream.Position;
            binaryWriter.Write(PackageSize);//数据包大小
        }
        public int GetSize() {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(0);
            binaryWriter.Write(PackageSize);
            return (int)memoryStream.Length;
        }
        public void DeCode(byte[] bp) {
            MemoryStream memoryStream = new MemoryStream(bp);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Flag = (CommonLib.PackageFlag)binaryReader.ReadInt32();
            PackageSize = binaryReader.ReadInt32();
        }
    }
    public class PackageData//数据包内容
    {
        public Vector3 vector3;
        public byte[] data;
        public Point3 point3;
        //玩家ID
        public string GUID;
        public void Serialize(ref BinaryWriter binaryWriter,out long Size)
        {
            //写其余数据
            Size = binaryWriter.BaseStream.Position;
            Write(ref binaryWriter);
            Size = binaryWriter.BaseStream.Position - Size;
        }
        public void DeCode(byte[] bp)
        {
            MemoryStream memoryStream = new MemoryStream(bp);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            Read(ref binaryReader);
        }
        public virtual void Write(ref BinaryWriter binaryWriter)
        {
            binaryWriter.Write(GUID);
            binaryWriter.Write(vector3.X);
            binaryWriter.Write(vector3.Y);
            binaryWriter.Write(vector3.Z);
            binaryWriter.Write(point3.X);
            binaryWriter.Write(point3.Y);
            binaryWriter.Write(point3.Z);
            if (data != null)
            {
                binaryWriter.Write(data.Length);
                binaryWriter.Write(data);
            }
            else
            {
                binaryWriter.Write(0);
            }
        }
        public virtual void Read(ref BinaryReader binaryReader)
        {
            GUID = binaryReader.ReadString();
            vector3.X = binaryReader.ReadSingle();
            vector3.Y = binaryReader.ReadSingle();
            vector3.Z = binaryReader.ReadSingle();
            point3.X = binaryReader.ReadInt32();
            point3.Y = binaryReader.ReadInt32();
            point3.Z = binaryReader.ReadInt32();
            int len = binaryReader.ReadInt32();
            data = binaryReader.ReadBytes(len);
        }
    }

}
