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
        Hello
        
        }
        public static byte[] Serialize(Package package) {
            MemoryStream memoryStream = new MemoryStream();
            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
            package.packageHeader.Serialize(ref binaryWriter,out long SizePos);
            package.packageData.Serialize(ref binaryWriter,out long Size);
            binaryWriter.Seek((int)SizePos,SeekOrigin.Begin);
            binaryWriter.Write((int)Size);
            return memoryStream.ToArray();
        }
        public static string GetNowProject(Project project) {
            XElement xElement = new XElement("Project");
            project.Save().Save(xElement);
            return xElement.ToString();
        }
    }
}
