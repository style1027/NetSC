using Engine;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.ModFileService
{
    public class ModInfoData
    {
        public string modName = string.Empty;
        public string modMd5 = string.Empty;
        public long modSize = 0;
    }

    public enum ModServicePackageType
    {
        ServerModInfoPackage,
        RequestModInfoPackage,
        ApplyDownloadPackage,
        ModFilePackage,
    }

    public class ModServicePackage
    {
        public ModServicePackageType PackageType { get; set; }
    }

    public class ServerModInfoPackage : ModServicePackage
    {
        public ServerModInfoPackage()
        {
            PackageType = ModServicePackageType.ServerModInfoPackage;
        }
        public List<ModInfoData> ModInfoDatas { get; set; }
    }

    public class RequestModInfoPackage : ModServicePackage
    {
        public RequestModInfoPackage()
        {
            PackageType = ModServicePackageType.RequestModInfoPackage;
        }
        public ModInfoData ModInfoData { get; set; }
    }

    public class ModFilePackage : ModServicePackage
    {
        public ModFilePackage()
        {
            PackageType = ModServicePackageType.ModFilePackage;
        }
        public Byte[] ModFileBytes { get; set; }
    }

    public static class Utils
    {
        public static string ModFileDirectory = Engine.Storage.GetSystemPath(ModsManager.ModsPath);
        public const Int16 ModServicePackageCheckCode = 0x3432;

        public static bool ModInfoListsHaveSameMd5s(List<ModInfoData> list1, List<ModInfoData> list2)
        {
            if (list1.Count != list2.Count)
            {
                return false;
            }
            var sortedList1 = list1.OrderBy(mod => mod.modMd5).ToList();
            var sortedList2 = list2.OrderBy(mod => mod.modMd5).ToList();
            for (int i = 0; i < sortedList1.Count; i++)
            {
                if (sortedList1[i].modMd5 != sortedList2[i].modMd5)
                {
                    return false;
                }
            }
            return true;
        }

        public static string GetModMd5(FileInfo fileInfo)
        {
            using (FileStream fileStream = fileInfo.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] data = new byte[fileStream.Length];
                fileStream.Read(data, 0, data.Length);
                return ModsManager.GetMd5(data);
            } 
        }

        public static void RemoveAllModFile()
        {
            if (Directory.Exists(ModFileDirectory))
            {
                Directory.Delete(ModFileDirectory, true);
            }
            Directory.CreateDirectory(ModFileDirectory);
        }

        public static byte[] CodePackage(ModServicePackage package)
        {
            string packageJson = JsonConvert.SerializeObject(package);
            byte[] packageBytes = Encoding.UTF8.GetBytes(packageJson);
            byte[] packagedData = AddPackageHeader(packageBytes, package.PackageType);
            return packagedData;
        }

        public static byte[] CodePackage(ModServicePackageType packageType)
        {
            byte[] header = BitConverter.GetBytes(ModServicePackageCheckCode);
            byte[] dataLength = BitConverter.GetBytes((UInt16)0);
            byte[] result = CombineByteArrays(header, dataLength, packageType.GetBytes());
            return result;
        }
        public static byte[] CodePackage(ModServicePackageType packageType, UInt16 number, byte[] data)
        {
            byte[] header = BitConverter.GetBytes(ModServicePackageCheckCode);
            byte[] dataLength = BitConverter.GetBytes((UInt16)data.Length);
            byte[] result = CombineByteArrays(header, dataLength, packageType.GetBytes(), BitConverter.GetBytes(number), data);
            return result;
        }

        public static byte[] GetFile(string fileName)
        {
            /*
            foreach (ModEntity modEntity in ModsManager.ModListAll)
            {
                if (modEntity.ModFilePath != null)
                {
                    if (Engine.Storage.GetFileName(modEntity.ModFilePath) == fileName)
                    {
                        return modEntity.ModArchive.ZipFileStream;
                    }
                }
            }
            */
            FileInfo fileInfo = new FileInfo(Path.Combine(ModFileDirectory, fileName));
            using (FileStream fileStream = fileInfo.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] data = new byte[fileStream.Length];
                fileStream.Read(data, 0, data.Length);
                return data;
            }
        }

        public static byte[] AddPackageHeader(byte[] data, ModServicePackageType packageType)
        {
            byte[] header = BitConverter.GetBytes(ModServicePackageCheckCode);
            byte[] dataLength = BitConverter.GetBytes((UInt16)data.Length);
            byte[] packageHeader = CombineByteArrays(header, dataLength, packageType.GetBytes());
            byte[] result = CombineByteArrays(packageHeader, data);
            return result;
        }

        public static byte[] CombineByteArrays(params byte[][] arrays)
        {
            byte[] result = new byte[arrays.Sum(a => a.Length)];
            int offset = 0;
            foreach (var array in arrays)
            {
                Buffer.BlockCopy(array, 0, result, offset, array.Length);
                offset += array.Length;
            }
            return result;
        }

        private static byte[] GetBytes(this ModServicePackageType packageType)
        {
            return BitConverter.GetBytes((Int16)packageType);
        }

        public static byte[] StreamToBytes(Stream stream)
        {
            using (MemoryStream memoryStream = new MemoryStream())
            {
                stream.CopyTo(memoryStream);
                return memoryStream.ToArray();
            }
        }
    }
}
