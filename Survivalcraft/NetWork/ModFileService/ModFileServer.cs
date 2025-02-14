using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Engine;
using Newtonsoft.Json;

namespace Game.NetWork.ModFileService
{
    public static class ModFileServer
    {
        public static HttpListener listener = new HttpListener();
        public static List<ModInfoData> ServerModInfoList = Utils.GetModInfoDatas();
        public static string ServerModInfoData = JsonConvert.SerializeObject(ServerModInfoList);

        public static void StartServer(string address)
        {
            listener.Start();
            listener.Prefixes.Add(address);
            foreach (var modInfo in ServerModInfoList)
            {
                listener.Prefixes.Add(address + modInfo.modMd5 + "/");
            }
            ThreadPool.QueueUserWorkItem((o) =>
            {
                Listen(address);
            });
        }

        private static void Listen(string address)
        {
            while (listener.IsListening)
            {
                ThreadPool.QueueUserWorkItem((c) =>
                {
                    var context = c as HttpListenerContext;
                    try
                    {
                        string requestUrl = context.Request.Url.AbsolutePath;
                        if (requestUrl == string.Empty || requestUrl == "/")
                        {
                            byte[] buffer = Encoding.UTF8.GetBytes(ServerModInfoData);
                            context.Response.ContentLength64 = buffer.Length;
                            context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                        }
                        else
                        {
                            string modMd5 = requestUrl.Split('/')[1];
                            var modInfo = ServerModInfoList.FirstOrDefault(m => m.modMd5 == modMd5);
                            if (modInfo != null)
                            {
                                string filePath = Path.Combine(Utils.ModFileDirectory, modInfo.modName);
                                if (File.Exists(filePath))
                                {
                                    try
                                    {
                                        context.Response.ContentType = "application/zip";
                                        string encodedFileName = Uri.EscapeDataString(modInfo.modName);
                                        context.Response.AddHeader("Content-Disposition", $"attachment; filename=\"{encodedFileName}\"; filename*=UTF-8''{encodedFileName}");
                                        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                                        {
                                            byte[] buffer = new byte[1024 * 16];
                                            int read;
                                            while ((read = fs.Read(buffer, 0, buffer.Length)) > 0)
                                            {
                                                context.Response.OutputStream.Write(buffer, 0, read);
                                            }
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        Log.Error($"发送文件时发生异常: {ex.Message}");
                                        context.Response.StatusCode = 500;
                                    }
                                }
                                else
                                {
                                    context.Response.StatusCode = 404;
                                    Log.Error("未找到文件");
                                }
                            }
                            else
                            {
                                context.Response.StatusCode = 404;
                                Log.Error("未找到文件");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex.Message);
                    }
                    finally
                    {
                        context.Response.OutputStream.Close();
                        context.Response.Close();
                    }
                }, listener.GetContext());
            }
        }
    }
}
