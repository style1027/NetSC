using System;
using System.Collections.Generic;
using Engine;

namespace Game.NetWork
{
    public enum PacketType : byte
    {
        Pickable,
        SubsystemBody,
        SubsystemTerrain,
        ComponentPlayer,
        ComponentVitalStat,
        ComponentClothing,
        PlayerData,
        Message,
        SubsystemTime,
        SubsystemSky,
        SubsystemWeather,
        SubsystemInventory,
        ComponentBehavior,
        Entity,
        ComponentHealth,
        SubsystemElectricity,
        Projectile,
        ComponentMount,
        ComponentSickness,
        ComponentFlu,
        ComponentOnFire,
        ComponentSleep,
        ComponentFurnace,
        Territoriy,
        Furniture,
        Explosion,
        MovingBlockSet,
        InventoryOpen,                          // 打开某些方块或动物实体的背包，比如：箱子，熔炉，发射器
        SubsystemPlayers,





        ModPackage  = 255                   // 为后面的mod数据传输做保留

    }

    public class PackageManager
    {
        private static Dictionary<byte, IPackage> Packages = new Dictionary<byte, IPackage>();
        private static List<IPackage> ReceivedPackages = new List<IPackage>();
        private static Dictionary<byte, Action<IPackage>> PackageHandle = new Dictionary<byte, Action<IPackage>>();
        private static PacketType Last;
        public static void Initialize()
        {
            Packages.Clear();
            RegisterPackage(new Packages.ComponentClothingPackage());
            RegisterPackage(new Packages.ComponentFluPackage());
            RegisterPackage(new Packages.ComponentFurnacePackage());
            RegisterPackage(new Packages.ComponentHealthPackage());
            RegisterPackage(new Packages.ComponentInventoryPackage());
            RegisterPackage(new Packages.ComponentBehaviorPackage());
            RegisterPackage(new Packages.ComponentMountPackage());
            RegisterPackage(new Packages.ComponentOnFirePackage());
            RegisterPackage(new Packages.ComponentPlayerPackage());
            RegisterPackage(new Packages.ComponentSicknessPackage());
            RegisterPackage(new Packages.ComponentSleepPackage());
            RegisterPackage(new Packages.ComponentVitalStatPackage());
            RegisterPackage(new Packages.FurniturePackage());
            RegisterPackage(new Packages.EntityPackage());
            RegisterPackage(new Packages.MessagePackage());
            RegisterPackage(new Packages.MovingBlockPackage());
            RegisterPackage(new Packages.PickablePackage());
            RegisterPackage(new Packages.PlayerDataPackage());
            RegisterPackage(new Packages.ProjectilePackage());
            RegisterPackage(new Packages.SubsystemBodyPackage());
            RegisterPackage(new Packages.SubsystemElectricityPackage());
            RegisterPackage(new Packages.SubsystemSkyPackage());
            RegisterPackage(new Packages.SubsystemTerrainPackage());
            RegisterPackage(new Packages.SubsystemTimePackage());
            RegisterPackage(new Packages.SubsystemWeatherPackage());
            RegisterPackage(new Packages.TerritoriyPackage());
            RegisterPackage(new Packages.ExplosionsPackage());
            RegisterPackage(new Packages.BlockEditPackage());
            RegisterPackage(new Packages.SubsystemPlayersPackage());
        }

        public static void RegisterPackage(IPackage package)
        {
            Packages.Add(package.ID, package);
        }

        public static void UnRegisterPackage(IPackage package)
        {
            if(Packages.ContainsKey(package.ID)) Packages.Remove(package.ID);
        }

        public static void RegisterPackageHanlde(PackageFlag packageFlag,Action<IPackage> action)
        {
            byte id = (byte)packageFlag;
            if (!PackageHandle.ContainsKey(id))
            {
                PackageHandle[(byte)packageFlag] += action;
            }
            else PackageHandle[(byte)packageFlag] += action;

        }

        public static void UnRegisterPackageHanlde(PackageFlag packageFlag, Action<IPackage> action)
        {
            byte id = (byte)packageFlag;
            if (PackageHandle.ContainsKey(id))
            {
                PackageHandle[id] -= action;
            }
        }

        public static void HandlePackages(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            for (int i = 0; i < ReceivedPackages.Count; i++)
            {
                var p = ReceivedPackages[i];
                try
                {
                    p.Handle(projectNet, netNode, isServer);
                    if (PackageHandle.TryGetValue(p.ID, out var hanlde)) hanlde?.Invoke(p);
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
#if VERIFY
                byte check = reader.ReadByte();
                if (check == 0x15)
#else
                if (true)
#endif
                {
                    if (Packages.TryGetValue(type, out var pp))
                    {
                        object obj = Activator.CreateInstance(pp.GetType());
                        IPackage package = (IPackage)obj;
                        package.From = from;
                        Last = (PacketType)pp.ID;
                        package.ReadData(reader);
                        ReceivedPackages.Add(package);
                    } 
                    else
                    {
#if DEBUG
                        Log.Information(string.Format($"不存在的包类型{type}"));
#endif
                        break;
                    }
                }
                else
                {
#if DEBUG
                    Log.Information($"解包错误,最后的解包类型{Last}");
#endif
                    break;
                }
            }
        }
    }
}
