using Engine;
using Newtonsoft.Json;
using SuperSimpleTcp;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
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
        private static ConcurrentDictionary<ushort, byte[]> receivedPackets = new ConcurrentDictionary<ushort, byte[]>();
        public static int DownloadingModFileSize = 0;
        public static List<ModInfoData> NeedDownloadModInfo = new List<ModInfoData>();
        public static int DownloadingModFileIndex = 0;
        public static SimpleTcpClient simpleTcpClient;

        // 启动客户端
        public static void StartClient()
        {
            // 创建一个新的 SuperSimpleTcp 客户端实例
            var simpleTcpClient = new SimpleTcpClient("127.0.0.1:28889");

            // 注册数据接收事件
            simpleTcpClient.Events.DataReceived += (sender, msg) =>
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
                        CheckModNeedDownload(simpleTcpClient, serverModInfoPackage.ModInfoDatas);
                        break;
                    case (Int16)ModServicePackageType.ApplyDownloadPackage:
                        StartDownloadModFile();
                        break;
                    case (Int16)ModServicePackageType.ModFilePackage:
                        ProcessDownloadingModFile(msg.Data);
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
            simpleTcpClient.Connect();
        }

        // 从服务器请求Mod
        public static void CheckModNeedDownload(SimpleTcpClient client, List<ModInfoData> serverModInfo)
        {
            var modInfoData = new List<ModInfoData>();
            /*
            var modList = ModsManager.ModList;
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
            */
            if (!Utils.ModInfoListsHaveSameMd5s(modInfoData, serverModInfo))
            {
                NeedDownloadModInfo = serverModInfo;
                Utils.RemoveAllModFile();
                RequestModFromServer(client);
            }
        }

        public static void RequestModFromServer(SimpleTcpClient client)
        {
            if (DownloadingModFileIndex >= NeedDownloadModInfo.Count)
            {
                Log.Information("所有文件已下载完成");
                GameRestarter.RestartGame();
                return;
            }
            RequestModInfoPackage requestModInfoPackage = new RequestModInfoPackage()
            {
                ModInfoData = NeedDownloadModInfo[DownloadingModFileIndex]
            };
            Log.Information("发送请求下载包");
            client.Send(Utils.CodePackage(requestModInfoPackage));
            DownloadingModFileData = NeedDownloadModInfo[DownloadingModFileIndex];
        }

        public static void StartDownloadModFile()
        {
            IsDownloadingModFile = true;
            Console.WriteLine("开始下载文件");
            RepeatedTask repeatedTask = new RepeatedTask(100);
            repeatedTask.SetTask(() =>
            {
                if (DownloadingModFileSize == DownloadingModFileData.modSize)
                {
                    Console.WriteLine("文件下载完成");
                    byte[] modBytes = ReassembleModFile();
                    SaveModFile(modBytes, DownloadingModFileData.modName);
                    repeatedTask.StopTask();
                    DownloadingModFileIndex += 1;
                    IsDownloadingModFile = false;
                    DownloadingModFileSize = 0;
                    DownloadingModFileData = null;
                    receivedPackets = new ConcurrentDictionary<ushort, byte[]>();
                    RequestModFromServer(simpleTcpClient);
                }
            });
        }

        public static void ProcessDownloadingModFile(ArraySegment<byte> data)
        {
            short checkNumber = BitConverter.ToInt16(data.Array, data.Offset);
            ushort dataLength = BitConverter.ToUInt16(data.Array, data.Offset + 2);
            short packageBytes = BitConverter.ToInt16(data.Array, data.Offset + 4);
            ushort packetNumber = BitConverter.ToUInt16(data.Array, data.Offset + 6);

            // 提取包内容
            byte[] content = new byte[dataLength];
            Buffer.BlockCopy(data.Array, data.Offset + 8, content, 0, dataLength);
            receivedPackets[packetNumber] = content;
            Interlocked.Add(ref DownloadingModFileSize, dataLength);
            ArraySegment<byte> newData = new ArraySegment<byte>(data.Array, data.Offset + 8 + dataLength, data.Count - 8 - dataLength);
            if (newData.Count > 0)
            {
                ProcessDownloadingModFile(newData);
            }
        }

        public static byte[] ReassembleModFile()
        {
            var orderedPackets = receivedPackets.OrderBy(kvp => kvp.Key).Select(kvp => kvp.Value).ToList();
            int totalSize = orderedPackets.Sum(packet => packet.Length);
            byte[] fullModData = new byte[totalSize];
            int offset = 0;
            foreach (var packet in orderedPackets)
            {
                Buffer.BlockCopy(packet, 0, fullModData, offset, packet.Length);
                offset += packet.Length;
            }
            return fullModData;
        }

        public static void SaveModFile(byte[] modBytes, string modName)
        {
            string modFilePath = Path.Combine(Utils.ModFileDirectory, modName);
            File.WriteAllBytes(modFilePath, modBytes);
        }
    }
}