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
        Project,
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
        ComponentHealth

    }
    public class PackageManager
    {
        private static Dictionary<byte, IPackage> Packages = new Dictionary<byte, IPackage>();

        public static void Initialize()
        {
            Packages.Clear();
        }

        public static void RegisterPackage(IPackage package)
        {
            Packages.Add(package.ID, package);
        }

        public static void HanldePackage(PackageStreamReader reader)
        {
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                byte type = reader.ReadByte();
                if (Packages.TryGetValue(type, out var pp))
                {
                    pp.ReadData(reader);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(string.Format("不存在的包类型{0}", type));
                    break;
                }
            }
        }
    }
}
