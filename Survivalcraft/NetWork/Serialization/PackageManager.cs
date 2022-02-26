using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public enum PacketType : sbyte
    {
        Pickable,
        SubsystemBody,
        SubsystemTerrain,
        ComponentPlayer,
        Audio,
        ComponentVitalStat,
        ComponentClothing,
        PlayerData,
        Message,
        SubsystemTime,
        SubsystemSky,
        SubsystemWeather,
        SubsystemInventory,
        ComponentLocomotion,
        Entity,
        ComponentCreatureModel,
        ComponentHealth,
        SubsystemElectricity,
        Projectile,
        ComponentMount,
        ComponentSickness,
        ComponentFlu

    }
    public class PackageManager
    {
        private static Dictionary<byte, IPackage> Packages = new Dictionary<byte, IPackage>();

        public static void Initialize()
        {
            Packages.Clear();
            RegisterPackage(new Packages.AudioPackage());
            RegisterPackage(new Packages.ComponentClothingPackage());
            RegisterPackage(new Packages.ComponentCreatureModelPackage());
            RegisterPackage(new Packages.ComponentFluPackage());
            RegisterPackage(new Packages.ComponentHealthPackage());
            RegisterPackage(new Packages.ComponentInventoryPackage());
            RegisterPackage(new Packages.ComponentMountPackage());
            RegisterPackage(new Packages.ComponentLocomotionPackage());
            RegisterPackage(new Packages.ComponentPlayerPackage());
            RegisterPackage(new Packages.ComponentSicknessPackage());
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


        }
        private static PacketType Last;

        public static void RegisterPackage(IPackage package)
        {
            Packages.Add(package.ID, package);
        }

        public static void HandlePackage(PackageStreamReader reader)
        {
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                byte type = reader.ReadByte();
                byte check = reader.ReadByte();
                if (check == 0x15)
                {
                    if (Packages.TryGetValue(type, out var pp))
                    {
                        Last = (PacketType)pp.ID;
                        pp.ReadData(reader);
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine(string.Format("不存在的包类型{0}", type));
                        break;
                    }
                }
                else
                {
                    Console.WriteLine("error package,last is ::"+Last);
                    break;
                }
            }
        }
    }
}
