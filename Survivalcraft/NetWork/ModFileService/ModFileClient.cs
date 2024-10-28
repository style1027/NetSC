using Engine;
using Newtonsoft.Json;
using SuperSimpleTcp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Game.NetWork.ModFileService
{
    public static class ModFileClient
    {
        // 服务器上的Mod信息数据列表
        public static List<ModInfoData> NeedModInfoDatas = new List<ModInfoData>();

        public static bool IsDownloadingModFile = false;
        public static string DownloadingModFileName = "";
        public static float DownloadingModFileProcess = 0;
        // 启动客户端
        public static void StartClient()
        {
            // 创建一个新的 SuperSimpleTcp 客户端实例
            var client = new SimpleTcpClient("127.0.0.1:28889");

            // 注册数据接收事件
            client.Events.DataReceived += (sender, msg) =>
            {
                var serializeModServiceData = Encoding.UTF8.GetString(msg.Data.Array, msg.Data.Offset, msg.Data.Count);
                var modServicePackage = JsonConvert.DeserializeObject<ModServicePackage>(serializeModServiceData);
                switch (modServicePackage.PackageType)
                {
                    case ModServicePackageType.ServerModInfoPackage:
                        var serverModInfoPackage = JsonConvert.DeserializeObject<ServerModInfoPackage>(serializeModServiceData);
                        RequestModFromServer(client, serverModInfoPackage.ModInfoDatas);
                        break;
                    case ModServicePackageType.ModFilePackage:
                        var modFilePackage = JsonConvert.DeserializeObject<ModFilePackage>(serializeModServiceData);
                        ProcessModFilePackage(modFilePackage);
                        break;
                }
            };

            // 连接到服务器
            client.Connect();
            Log.Information("Connected to server.");
        }

        // 从服务器请求Mod
        public static void RequestModFromServer(SimpleTcpClient client, List<ModInfoData> serverModInfo)
        {
            var modList = ModsManager.ModList;
            var modInfoData = new List<ModInfoData>();
            foreach (var mod in modList)
            {
                if (mod.IsSystemMod == false)
                {
                    modInfoData.Add(new ModInfoData
                    {
                        modName = mod.modInfo.Name,
                        modMd5 = mod.ResourcesMd5,
                        modSize = Utils.GetFileSizeInBytes(mod.ModFilePath)
                    });
                }
            }
            if (Utils.ModInfoListsHaveSameMd5s(modInfoData, serverModInfo))
            {
                foreach (var mod in modInfoData)
                {
                    RequestModInfoPackage requestModInfoPackage = new RequestModInfoPackage()
                    {
                        RequestModName = mod.modName
                    };
                    var requestModInfoPackageByte = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(requestModInfoPackage));
                    client.Send(requestModInfoPackageByte);
                    IsDownloadingModFile = true;
                    DownloadingModFileName = mod.modName;
                    while (IsDownloadingModFile)
                    {
                        // 在这里让线程休眠一段时间，避免CPU空转
                        Thread.Sleep(100);
                    }
                }
            }
        }

        public static void ProcessModFilePackage(ModFilePackage modFilePackage) 
        {
            
        }
    }
}