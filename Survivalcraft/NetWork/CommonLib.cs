using System;
using System.Net;
using System.IO;
using Engine;
using System.Collections.Generic;
using GameEntitySystem;
using System.Xml.Linq;
using System.IO.Compression;
using System.Linq;
using Engine.Graphics;
using System.Globalization;

using LiteNetLib;

namespace Game.NetWork
{
    public static class CommonLib
    {
        public const int DISCONNECT_TIMEOUT = 3000;



        public static NetWorkServer NetWorkServer = new NetWorkServer();
        public static NetWorkClient NetWorkClient = new NetWorkClient();

        public static bool ReadyToPlay = false;

        public static Texture2D BlockTexture;

        public static WorkType WorkType_
        {
            get
            {
                if (NetWorkServer.WorkStatus==WorkStatus.On) return WorkType.Server;
                else if (NetWorkClient.WorkStatus==WorkStatus.On) return WorkType.Client;
                else return WorkType.Local;
            }

        }


        public static DeliveryMethod GetDeliveryMethod(PackageFlag flag)
        {
            switch (flag)
            {
                case PackageFlag.ComponentBody:
                case PackageFlag.PlayerInput:
                    return DeliveryMethod.Unreliable;
                case PackageFlag.PlayerDig:
                    return DeliveryMethod.Sequenced;
                case PackageFlag.TerrainChunk:
                case PackageFlag.RequestPickableRemove:
                    return DeliveryMethod.ReliableUnordered;
                case PackageFlag.Pickable:
                case PackageFlag.PickableRemove:
                default:
                    return DeliveryMethod.ReliableOrdered;
            }
        }

        public static string GetStackTraceModelName()
        {
            //当前堆栈信息
            System.Diagnostics.StackTrace st = new System.Diagnostics.StackTrace();
            System.Diagnostics.StackFrame[] sfs = st.GetFrames();
            //过虑的方法名称,以下方法将不会出现在返回的方法调用列表中
            string _fullName = string.Empty;
            string _methodName = string.Empty;
            for (int i = 1; i < sfs.Length; ++i)
            {
                //非用户代码,系统方法及后面的都是系统调用，不获取用户代码调用结束
                if (System.Diagnostics.StackFrame.OFFSET_UNKNOWN == sfs[i].GetILOffset()) break;
                _methodName = sfs[i].GetMethod().Name;
                _fullName = sfs[i].GetMethod().DeclaringType.Name + "." + _methodName + "()->" + _fullName;
            }
            return _fullName.TrimEnd('-', '>');
        }

        public static string GetInnerIp()
        {
            var ipHost = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (var ip in ipHost)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return ipHost[0].ToString();
        }
        
        public static bool Resolve(string ip, out IPEndPoint ep)
        {
            if (Uri.TryCreate(string.Format("http://{0}", ip), UriKind.Absolute, out Uri uri))
            {
                int port = uri.IsDefaultPort ? 8080 : uri.Port;
                if (IPAddress.TryParse(ip, out IPAddress addr))
                {
                    ep = new IPEndPoint(addr, port);
                    return true;
                }
                var entry = Dns.GetHostEntry(uri.Host);
                if (entry.AddressList.Length > 0)
                {
                    ep = new IPEndPoint(entry.AddressList[0], port);
                    return true;
                }
            }
            ep = null;
            return false;
        }

        public static string GetNowProject(Project project)
        {
            XElement xElement = new XElement("Project");
            project.Save().Save(xElement);
            return xElement.ToString();
        }

        public static Stream StreamCompress(Stream input)
        {
            return new GZipStream(input, CompressionLevel.Optimal, true);
        }
        public static byte[] Compress(Stream stream)
        {
            stream.Position = 0L;
            byte[] data = new byte[stream.Length];
            stream.Read(data, 0, (int)stream.Length);
            return Compress(data);
        }
        public static byte[] Compress(byte[] datas)
        {
            using (MemoryStream outStream = new MemoryStream())
            {
                using (GZipStream zipStream = new GZipStream(outStream, CompressionLevel.Optimal, true))
                {
                    zipStream.Write(datas, 0, datas.Length);
                    zipStream.Close(); //很重要，必须关闭，否则无法正确解压
                    return outStream.ToArray();
                }
            }
        }
        public static Stream StreamDecompress(Stream input)
        {
            return new GZipStream(input, CompressionMode.Decompress);
        }
        public static byte[] Decompress(byte[] inputBytes)
        {

            using (MemoryStream inputStream = new MemoryStream(inputBytes))
            {
                using (MemoryStream outStream = new MemoryStream())
                {
                    using (GZipStream zipStream = new GZipStream(inputStream, CompressionMode.Decompress))
                    {
                        zipStream.CopyTo(outStream);
                        zipStream.Close();
                        return outStream.ToArray();
                    }
                }
            }
        }


        /// <summary>
        /// 获取时间戳，单位0.1ms
        /// </summary>
        /// <returns></returns>
        public static long GetMicroSeconds()
        {
            return DateTime.Now.Ticks / 10000;
        }

        //发生操作数据包
        public static void SendOpratePackage(byte[] data, PackageFlag flag, DeliveryMethod? method = null)
        {
            if (NetWorkClient.WorkStatus==WorkStatus.On)
            {
                Package package = NetWorkClient.MakePackage(flag, data);
                NetWorkClient.SendPackage(package, method);
            }
            else if (NetWorkServer.WorkStatus==WorkStatus.On)
            {
                Package package = NetWorkServer.MakePackage(flag, data);
                NetWorkServer.BroadcastPackage(package, false, false, method);
            }

        }
 





    }
}
