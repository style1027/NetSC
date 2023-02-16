using System;
using System.Collections.Generic;
using Engine;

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
#if DEBUG
            Log.Information(string.Format("注册Package[{0}]，ID:{1}", package.GetType().Name, DefinedPackages.Count));
#endif
            package.ID = (byte)DefinedPackages.Count;
            RegPackages.Add(package.GetType(),package.ID);
            DefinedPackages.Add(package.ID, package);
        }
        public static byte FindPackageId(IPackage package)
        {
            return RegPackages[package.GetType()];
        }

        public static void UnRegisterPackage(IPackage package)
        {
            if(DefinedPackages.ContainsKey(package.ID)) DefinedPackages.Remove(package.ID);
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
                    Log.Information($"[{p.GetType().Name}]处理出错:{e.Message}");
                }
            }
            ReceivedPackages.Clear();
        }

        public static void DecodePackages(PackageStreamReader reader, IClient from)
        {
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                byte type = reader.ReadByte();
                if (DefinedPackages.TryGetValue(type, out var pp))
                {
                    object obj = Activator.CreateInstance(pp.GetType());
                    IPackage package = (IPackage)obj;
                    package.From = from;
                    package.ReadData(reader);
                    ReceivedPackages.Add(package);
                }
                else
                {
                    Log.Information(string.Format($"不存在的包类型{type}"));
                    break;
                }
            }
        }
    }
}
