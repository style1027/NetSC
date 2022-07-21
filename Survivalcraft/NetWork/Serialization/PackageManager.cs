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
        ComponentModel,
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
        Territoriy

    }
    public class PackageManager
    {
        private static Dictionary<byte, IPackage> Packages = new Dictionary<byte, IPackage>();
        private static List<IPackage> ReceivedPackages = new List<IPackage>();
        private static PacketType Last;

        public static void Initialize()
        {
            Packages.Clear();
            RegisterPackage(new Packages.ComponentClothingPackage());
            RegisterPackage(new Packages.ComponentFluPackage());
            RegisterPackage(new Packages.ComponentFurnacePackage());
            RegisterPackage(new Packages.ComponentHealthPackage());
            RegisterPackage(new Packages.ComponentInventoryPackage());
            RegisterPackage(new Packages.ComponentModelPackage());
            RegisterPackage(new Packages.ComponentMountPackage());
            RegisterPackage(new Packages.ComponentOnFirePackage());
            RegisterPackage(new Packages.ComponentPlayerPackage());
            RegisterPackage(new Packages.ComponentSicknessPackage());
            RegisterPackage(new Packages.ComponentSleepPackage());
            RegisterPackage(new Packages.ComponentVitalStatPackage());
            RegisterPackage(new Packages.EntityPackage());
            RegisterPackage(new Packages.MessagePackage());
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
        }

        public static void RegisterPackage(IPackage package)
        {
            Packages.Add(package.ID, package);
        }
        public static void HandlePackages(ProjectNet projectNet,NetNode netNode,bool isServer)
        {
            for (int i = 0; i < ReceivedPackages.Count; i++)
            {
                try
                {
                    ReceivedPackages[i].Handle(projectNet, netNode, isServer);
                }
                catch (Exception e)
                {
                    Log.Information($"[{ReceivedPackages[i].GetType().Name}]处理出错:{e.Message}");
                }
            }
            ReceivedPackages.Clear();
        }
        public static void DecodePackages(PackageStreamReader reader,IClient from)
        {
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                byte type = reader.ReadByte();
                byte check = reader.ReadByte();
                if (check == 0x15)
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
