using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Principal;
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
                if (BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset) != Utils.ModServicePackageCheckCode)
                {
                    Log.Error("不规范的模组包" + BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset).ToString());
                    return;
                }
                switch (BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset + 4))
                {
                    case (Int16)ModServicePackageType.RequestModInfoPackage:
                        var requestModInfoPackage = JsonConvert.DeserializeObject<RequestModInfoPackage>(Encoding.UTF8.GetString(msg.Data.Array, msg.Data.Offset + 6, msg.Data.Count - 6));
                        SendModFile(server, msg.IpPort, requestModInfoPackage.ModInfoData);
                        break;
                    default:
                        Log.Error("未知的模组包类型" + BitConverter.ToInt16(msg.Data.Array, msg.Data.Offset + 4));
                        break;
                }
            };

            // 注册客户端连接事件
            server.Events.ClientConnected += (sender, ipPort) =>
            {
                SendServerModInfo(server, ipPort.IpPort);
            };


            // 注册客户端断开连接事件
            server.Events.ClientDisconnected += (sender, ipPort) =>
            {
            };

            // 开始监听
            Task.Run(() =>
                 server.Start()
            );

        }

        public static void SendServerModInfo(SimpleTcpServer server, string ipPort)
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
            ServerModInfoPackage serverModInfoPackage = new ServerModInfoPackage
            {
                ModInfoDatas = modInfoData
            };
            var a = Utils.CodePackage(serverModInfoPackage);
            server.Send(ipPort, Utils.CodePackage(serverModInfoPackage));
        }

        public static void SendModFile(SimpleTcpServer server, string ipPort, ModInfoData modInfoData)
        {
            try
            {
                int blockSize = 1024;
                byte[] buffer = new byte[blockSize];
                int bytesRead;
                /*
                using (var modFileStream = new FileStream(Path.Combine(Utils.ModFilepath, modInfoData.modName), FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { }
                */
                byte[] modFileBytes = Utils.GetFile(modInfoData.modName);
                if (modFileBytes == null)
                {
                    Log.Information("没有找到模组" + modInfoData.modName);
                    return;
                }
                server.Send(ipPort, Utils.CodePackage(ModServicePackageType.ApplyDownloadPackage));
                Log.Information("ApplyDownloadPackage已发送");

                /*
                while ((bytesRead = modFileStream.Read(buffer, 0, blockSize)) > 0)
                {
                    byte[] block = new byte[bytesRead];
                    Array.Copy(buffer, block, bytesRead);

                    // ModFilePackage modFilePackage = new ModFilePackage()
                    // {
                    //     ModFileBytes = block
                    // };
                    // var modFilePackageByte = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(modFilePackage));
                    
                    server.Send(ipPort, block);
                }
                */

                server.Send(ipPort, modFileBytes);
                
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
        }
    }
}
