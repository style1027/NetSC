using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Engine;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Game.NetWork
{
    public class PackageManager
    {
        private static Dictionary<byte, IPackage> DefinedPackages = new Dictionary<byte, IPackage>();
        private static Dictionary<Type, byte> RegPackages = new Dictionary<Type, byte>();
        private static List<IPackage> ReceivedPackages = new List<IPackage>();

        public class TypeCompare : IComparer<Type>
        {
            public int Compare(Type x, Type y)
            {
                return string.Compare(x.FullName,y.FullName);
            }
        }

        public static void Initialize()
        {
            DefinedPackages.Clear();
            var list = typeof(PackageManager).Assembly.GetTypes();
            Type type = typeof(IPackage);
            List<Type> RegList = new List<Type>();
            TypeCompare typeCompare = new TypeCompare();
            foreach (var item in list)
            {
                if (type.IsAssignableFrom(item) && !item.IsInterface && !item.IsAbstract)
                {
                    RegList.Add(item);
                }
            }
            RegList.Sort(0,RegList.Count,typeCompare);
            foreach (var item in RegList)
            {
                var obj = Activator.CreateInstance(item);
                RegisterPackage(obj as IPackage);
            }
        }

        public static void RegisterPackage(IPackage package)
        {
            byte ID = (byte)DefinedPackages.Count;
#if DEBUG
            Log.Information(string.Format("注册Package[{0}]，ID:{1}", package.GetType().Name, ID));
#endif
            RegPackages.Add(package.GetType(), ID);
            DefinedPackages.Add(ID, package);
        }
        public static byte FindPackageId(IPackage package)
        {
            return RegPackages[package.GetType()];
        }

        public static void UnRegisterPackage(IPackage package)
        {
            if(DefinedPackages.ContainsKey(FindPackageId(package))) DefinedPackages.Remove(FindPackageId(package));
        }

        public static void HandlePackages(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            for (int i = 0; i < ReceivedPackages.Count; i++)
            {
                var p = ReceivedPackages[i];
                try
                {
                    p.Handle(projectNet, netNode, isServer);
                }
                catch (Exception e)
                {
                    Log.Error(string.Format("[{0}]{1}", p.GetType().Name, e.Message));

                }
            }
            ReceivedPackages.Clear();
        }

        public static T DecodePackage<T>(NetNode netNode, NetDataReader reader,NetPeer netPeer = null, ConnectionRequest request = null, IPEndPoint iPEndPoint = null) where T : class
        {
            var obj = DecodePackages(netNode, reader,netPeer, request, iPEndPoint)[0];
            return (T)obj;
        }

        public static List<IPackage> DecodePackages(NetNode netNode, NetDataReader reader, NetPeer netPeer = null, ConnectionRequest request = null, IPEndPoint iPEndPoint = null)
        {
            Client from = null;
            if (netNode != null)
            {
                from = netNode.Clients.Values.Where(client => { return (client.Peer != null && client.Peer == netPeer) || (client.Request != null && client.Request == request) || (client.IPPoint != null && client.IPPoint == iPEndPoint); }).FirstOrDefault();
            }
            if (from == null)
            {
                if (netPeer != null) from = new Client(netPeer);
                if (request != null) from = new Client(request);
                if (iPEndPoint != null) from = new Client(iPEndPoint);
            }
            List<IPackage> packages = new List<IPackage>();
            if (reader.AvailableBytes == 0) return packages;
            var preader = CommonLib.GetReader(reader);
            IPackage last = null;
            try
            {
                while (preader.BaseStream.Position < preader.BaseStream.Length)
                {
                    byte check = preader.ReadByte();
                    if (check != 0x88)
                    {
                        Log.Information("解包验证出错，上个包:" + (last == null ? "无" : last.GetType().Name));
                        break;
                    }
                    byte ID = preader.ReadByte();
                    if (DefinedPackages.TryGetValue(ID, out var pp))
                    {
                        object obj = Activator.CreateInstance(pp.GetType());
                        IPackage package = (IPackage)obj;
                        last = package;
                        package.From = from;
                        package.ReadData(preader);
                        packages.Add(package);
                    }
                    else
                    {
                        Log.Information(string.Format($"不存在的包ID:{ID}"));
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Information("接收到不规范的数据包，本次包读取失败");
            }
            return packages;
        }

    }
}
