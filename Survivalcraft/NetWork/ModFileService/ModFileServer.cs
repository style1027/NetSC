using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Engine;
using Newtonsoft.Json;
using SuperSimpleTcp;

namespace Game.NetWork.ModFileService
{
    public static class ModFileServer
    {
        public static void StartServer()
        {
            SimpleTcpServer server = new SimpleTcpServer("127.0.0.1:28889");

            // 注册数据接收事件
            server.Events.DataReceived += (sender, msg) =>
            {
                var serializeModServiceData = Encoding.UTF8.GetString(msg.Data.Array, msg.Data.Offset, msg.Data.Count);
                var modServicePackage = JsonConvert.DeserializeObject<ModServicePackage>(serializeModServiceData);
                switch (modServicePackage.PackageType)
                {
                    case ModServicePackageType.RequestModInfoPackage:
                        var requestModInfoPackage = JsonConvert.DeserializeObject<RequestModInfoPackage>(serializeModServiceData);
                        SendModFile(server, msg.IpPort, requestModInfoPackage.RequestModName);
                        break;
                }
            };

            // 注册客户端连接事件
            server.Events.ClientConnected += (sender, ipPort) =>
            {
            };


            // 注册客户端断开连接事件
            server.Events.ClientDisconnected += (sender, ipPort) =>
            {
            };

            // 开始监听
            server.Start();
        }

        public static void SendServerModInfo(SimpleTcpServer server, string ipPort)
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
            ServerModInfoPackage serverModInfoPackage = new ServerModInfoPackage()
            {
                ModInfoDatas = modInfoData
            };
            var serverModInfoPackageByte = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(serverModInfoPackage));
            server.Send(ipPort, serverModInfoPackageByte);
        }

        public static void SendModFile(SimpleTcpServer server, string ipPort, string modName)
        {
            //分块传输mod文件
            var modEntity = ModsManager.ModList.Find(mod => (mod.modInfo.Name == modName));
            if (modEntity != null)
            {
                var modFile = File.ReadAllBytes(modEntity.ModFilePath);

                int blockSize = 1024;
                for (int i = 0; i < modFile.Length; i += blockSize)
                {
                    int length = Math.Min(blockSize, modFile.Length - i);
                    byte[] block = new byte[length];
                    Array.Copy(modFile, i, block, 0, length);

                    ModFilePackage modFilePackage = new ModFilePackage()
                    {
                        ModFileBytes = block
                    };
                    var modFilePackageByte = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(modFilePackage));
                    server.Send(ipPort, modFilePackageByte);
                }
            }
        }
    }
}
