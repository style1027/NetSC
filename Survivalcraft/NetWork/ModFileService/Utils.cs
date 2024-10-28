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
        ModFilePackage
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
        public string RequestModName { get; set; }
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
        public static bool ModInfoListsHaveSameMd5s(List<ModInfoData> list1, List<ModInfoData> list2)
        {
            // 如果列表长度不同，直接返回false
            if (list1.Count != list2.Count)
            {
                return false;
            }

            // 对两个列表按照modMd5排序
            var sortedList1 = list1.OrderBy(mod => mod.modMd5).ToList();
            var sortedList2 = list2.OrderBy(mod => mod.modMd5).ToList();

            // 比较排序后列表中每个元素的modMd5
            for (int i = 0; i < sortedList1.Count; i++)
            {
                if (sortedList1[i].modMd5 != sortedList2[i].modMd5)
                {
                    return false;
                }
            }

            // 所有MD5值都相同
            return true;
        }
        public static long GetFileSizeInBytes(string filePath)
        {
            // 检查文件是否存在
            if (File.Exists(filePath))
            {
                // 使用 FileInfo 获取文件大小
                FileInfo fileInfo = new FileInfo(filePath);
                return fileInfo.Length;
            }
            else
            {
                // 文件不存在时返回 -1 或抛出异常
                return -1;
            }
        }
    }
}
