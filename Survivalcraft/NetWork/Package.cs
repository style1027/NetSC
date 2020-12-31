using System;
using Engine;
using System.Collections.Generic;
using System.IO;
namespace Game.NetWork
{
    public class Package {
        public PackageHeader packageHeader=new PackageHeader();
        public PackageData packageData=new PackageData();
    }
    public class PackageHeader {//数据包头部
        public int id=12;//标识
        public int PackageSize = 0;//数据包的大小
        public void Serialize(ref BinaryWriter binaryWriter,out long sizepos)
        {
            binaryWriter.Write(id);
            sizepos = binaryWriter.BaseStream.Position;
            binaryWriter.Write(PackageSize);//数据包大小
        }
        public int GetSize() {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            binaryWriter.Write(id);
            binaryWriter.Write(PackageSize);
            return (int)memoryStream.Length;
        }
        public void DeCode(byte[] bp) {
            MemoryStream memoryStream = new MemoryStream(bp);
            BinaryReader binaryReader = new BinaryReader(memoryStream);
            id = binaryReader.ReadInt32();
            PackageSize = binaryReader.ReadInt32();
        }
        public void DeSerialize(ref BinaryReader binaryReader)
        {
            id = binaryReader.ReadInt32();
            PackageSize = binaryReader.ReadInt32();
        }
    }
    public class PackageData//数据包内容
    {
        //玩家ID
        public int playerID = 0;
        public Vector3 vector3;
        public string msg;
        public byte[] data;
        public string GUID;
        public CommonLib.PackageFlag flag = 0;//操作标识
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
            binaryWriter.Write((int)flag);
            binaryWriter.Write(GUID);
            binaryWriter.Write(playerID);
            binaryWriter.Write(vector3.X);
            binaryWriter.Write(vector3.Y);
            binaryWriter.Write(vector3.Z);
            if(msg!=null)binaryWriter.Write(msg);
            binaryWriter.Write("");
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
            flag = (CommonLib.PackageFlag)binaryReader.ReadInt32();
            GUID = binaryReader.ReadString();
            playerID = binaryReader.ReadInt32();
            vector3.X = binaryReader.ReadSingle();
            vector3.Y = binaryReader.ReadSingle();
            vector3.Z = binaryReader.ReadSingle();
            msg = binaryReader.ReadString();
            int len = binaryReader.ReadInt32();
            data = binaryReader.ReadBytes(len);
        }
    }

}
