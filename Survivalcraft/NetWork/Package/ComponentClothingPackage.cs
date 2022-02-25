using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Engine;
using System.IO;

namespace Game.NetWork.Packages
{
    public class ComponentClothingPackage : IPackage
    {
        public enum DataType
        {
            RequestSkin,//请求皮肤
            ReplySkin,//回复皮肤
            WhoHas,//向客户端请求资源
            WhoHasReply//客户回应请求
        }
        public byte ID => (byte)PacketType.ComponentClothing;
        public Client To { get; set; }
        public Client Except { get; set; }

        public string SkinName;

        public DataType m_type;

        public ComponentClothingPackage()
        {

        }
        public ComponentClothingPackage(string skinName, DataType type)
        {
            m_type = type;
            SkinName = skinName;
        }

        public void WriteSkinData(string name, PackageStreamWriter writer)
        {
            using (Stream stream = Storage.OpenFile(Storage.CombinePaths(ModsManager.CharacterSkinsDirectoryName, name), OpenFileMode.Read))
            {
                byte[] data = ModsManager.StreamToBytes(stream);
                writer.Write(name);
                writer.Write(data.Length);
                writer.Write(data);
            }
        }

        public void ReadSkinData(PackageStreamReader reader)
        {
            SkinName = reader.ReadString();
            int len = reader.ReadInt32();
            byte[] data = reader.ReadBytes(len);
            using (Stream stream = new MemoryStream(data))
            {
                var texture = Engine.Media.Image.Load(stream);
                CharacterSkinsManager.AddNetSkin(reader.FromClient, SkinName, texture);
            }
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum<DataType>(m_type);
            switch (m_type)
            {
                case DataType.WhoHas:
                case DataType.RequestSkin:
                    writer.Write(SkinName);
                    break;
                case DataType.WhoHasReply:
                case DataType.ReplySkin:
                    //服务器回复皮肤资源
                    WriteSkinData(SkinName, writer);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<DataType>();
            switch (m_type)
            {
                case DataType.RequestSkin:
                    SkinName = reader.ReadString();
                    if (CharacterSkinsManager.HasSkinRes(SkinName))
                    {
                        reader.SocketNode.QueuePackage(new ComponentClothingPackage(SkinName, DataType.ReplySkin));
                    }
                    else
                    {
                        reader.SocketNode.QueuePackage(new ComponentClothingPackage(SkinName, DataType.WhoHas));
                    }
                    break;
                case DataType.ReplySkin:
                    ReadSkinData(reader);
                    break;
                case DataType.WhoHas:
                    SkinName = reader.ReadString();
                    if (CharacterSkinsManager.HasSkinRes(SkinName))
                    {
                        //客户端回应请求
                        reader.SocketNode.QueuePackage(new ComponentClothingPackage(SkinName, DataType.WhoHasReply));
                    }
                    break;
                case DataType.WhoHasReply:
                    ReadSkinData(reader);
                    reader.SocketNode.QueuePackage(new ComponentClothingPackage(SkinName, DataType.ReplySkin));
                    break;

            }
        }
    }
}
