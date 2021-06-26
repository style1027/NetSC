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
        public readonly PackageFlag Flag;
        public readonly Client FromClient;
        public byte FromClientID => FromClient != null ? FromClient.ID : (byte)0;
        public string Guid => FromClient != null ? FromClient.GUID : SettingsManager.UserId;
        public bool IsReadOnly => Reader != null;

        public NetDataReader Reader { get; private set; }
        public NetDataWriter Writer { get; private set; }

        public int PackageSize { get { return Writer == null ? (Reader == null ? 0 : Reader.RawDataSize) : Writer.Data.Length; } }

        private Package(PackageFlag flag, Client fromClient)
        {
            Flag = flag;
            FromClient = fromClient;
        }

        //解包的构造
        public static Package MakePackage(Client sender, NetDataReader reader)
        {
            var flag = (PackageFlag)reader.GetByte();
            var p = new Package(flag, sender);
            p.Reader = reader;
            return p;
        }

        //创建包的构造
        public static Package MakePackage(Client sender, PackageFlag flag)
        {
            var p = new Package(flag, sender);
            p.Writer = new NetDataWriter();
            p.Writer.Put((byte)flag);
            return p;
        }
        public RenderTarget2D ReadRenderTarget2D()
        {
            using (MemoryStream stream = new MemoryStream(ReadBytes())) {
                Image image = Image.Load(stream,ImageFileFormat.Bmp);
                RenderTarget2D texture2D = (RenderTarget2D)Texture2D.Load(image);
                return texture2D;
            }
        }

        public void WriteColor(Color color)
        {
            WriteByte(color.R);
            WriteByte(color.G);
            WriteByte(color.B);
            WriteByte(color.A);
        }
        public Color ReadColor()
        {
            return new Color(ReadByte(),ReadByte(), ReadByte(), ReadByte());
        }




    }
}
