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

        public static bool IsDownloadingModFile = false;
        public static ModInfoData DownloadingModFileData;
        public static float DownloadingModFileProgress = 0;
        public static Byte[] DownloadingModFileBytes;

        // 启动客户端
        public static void StartClient()
        {
            // 创建一个新的 SuperSimpleTcp 客户端实例
            var client = new SimpleTcpClient("127.0.0.1:28889");

            // 注册数据接收事件
            client.Events.DataReceived += (sender, msg) =>
            {
                if (IsDownloadingModFile)
                {
                    ProcessDownloadingModFile(msg.Data);
                    return;
                }
                if (BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset) != Utils.ModServicePackageCheckCode)
                {
                    Log.Error("不规范的模组包");
                    return;
                }
                switch (BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset + 4))
                {
                    case (Int16)ModServicePackageType.ServerModInfoPackage:
                        var serverModInfoPackage = JsonConvert.DeserializeObject<ServerModInfoPackage>(Encoding.UTF8.GetString(msg.Data.Array, msg.Data.Offset + 6, msg.Data.Count - 6));
                        RequestModFromServer(client, serverModInfoPackage.ModInfoDatas);
                        break;
                    case (Int16)ModServicePackageType.ApplyDownloadPackage:
                        StartDownloadModFile(msg.Data);
                        break;
                    default:
                        Log.Error("未知的模组包类型" + BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset + 4));
                        break;
                }
                /*
                string serializeModServiceData = Encoding.UTF8.GetString(msg.Data.Array, msg.Data.Offset, msg.Data.Count);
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
                */
            };

            // 连接到服务器
            Task.Run(() =>
                client.Connect()
            );
        }

        // 从服务器请求Mod
        public static void RequestModFromServer(SimpleTcpClient client, List<ModInfoData> serverModInfo)
        {
            var modList = ModsManager.ModList;
            var modInfoData = new List<ModInfoData>();
            FastDebugModEntity fastDebugModEntity = (FastDebugModEntity)modList.Find(px => px.modInfo.PackageName == "com.fastdebug");
            foreach (var modFlieInfo in fastDebugModEntity.FModFiles)
            {
                modInfoData.Add(new ModInfoData
                {
                    modName = modFlieInfo.Value.Name,
                    modMd5 = Utils.GetModMd5(modFlieInfo.Value),
                    modSize = modFlieInfo.Value.Length
                });
            }
            if (!Utils.ModInfoListsHaveSameMd5s(modInfoData, serverModInfo))
            {
                // Utils.RemoveAllModFile();
                RequestModInfoPackage requestModInfoPackage = new RequestModInfoPackage()
                {
                    ModInfoData = serverModInfo[0]
                };
                Log.Information("发送请求下载包");
                client.Send(Utils.CodePackage(requestModInfoPackage));
                DownloadingModFileData = serverModInfo[0];
            }
        }

        public static void StartDownloadModFile(ArraySegment<byte> data)
        {
            IsDownloadingModFile = true;
            Log.Information("开始下载文件");
            // 包头为6个字节，如果超过6则说明粘包了
            if (data.Count > 6)
            {
                Log.Error("粘包了");
                var ModFileData = new ArraySegment<byte>(data.Array, data.Offset + 6, data.Count - 6);
                ProcessDownloadingModFile(ModFileData);
            }
        }

        public static void ProcessDownloadingModFile(ArraySegment<byte> data)
        {
            if (IsDownloadingModFile)
            {
                if (DownloadingModFileBytes == null)
                {
                    DownloadingModFileBytes = new byte[0];
                }
                Log.Information(DownloadingModFileProgress);
                DownloadingModFileBytes = Utils.CombineByteArrays(DownloadingModFileBytes, data.Array);
                DownloadingModFileProgress = (DownloadingModFileBytes.Length * 1.0f / DownloadingModFileData.modSize) * 100;
                if (DownloadingModFileData.modSize <= DownloadingModFileBytes.Length)
                {
                    IsDownloadingModFile = false;
                    Log.Information("文件下载完成");
                    SaveModFile();
                    DownloadingModFileProgress = 0;
                    DownloadingModFileData = null;
                }
            }
        }

        public static void SaveModFile()
        {
        }
    }
}