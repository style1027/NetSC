using Engine;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Game.NetWork.ModFileService
{
    public static class ModFileClient
    {
        public static BusyDialog BusyDialog = new BusyDialog(null, null);

        public static void DownloadModAndJoinServer(string address, IPEndPoint ep, string pwd)
        {
            BusyDialog.LargeMessage = "正在连接至模组服务器";
            BusyDialog.SmallMessage = string.Empty;
            DialogsManager.ShowDialog(null, BusyDialog);
            StartClient(address, ep, pwd);
        }

        public static async void StartClient(string address, IPEndPoint ep, string pwd)
        {
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    HttpResponseMessage response = await client.GetAsync(address);
                    response.EnsureSuccessStatusCode();
                    string jsonString = await response.Content.ReadAsStringAsync();
                    List<ModInfoData> modInfoDatas = JsonConvert.DeserializeObject<List<ModInfoData>>(jsonString);
                    BusyDialog.LargeMessage = "已获取服务器模组数据，正在下载";
                    BusyDialog.SmallMessage = string.Empty;
                    if (Utils.ModInfoListsHaveSameMd5s(Utils.GetModInfoDatas(), modInfoDatas))
                    {
                        DialogsManager.HideAllDialogs();
                        ScreensManager.SwitchScreen("GameLoading", null, null, ep, pwd);
                        return;
                    }
                    else
                    {
                        Utils.CacheAllModFile();
                        if (modInfoDatas != null && modInfoDatas.Count != 0)
                        {
                            for (int i = 0; i < modInfoDatas.Count; i++)
                            {
                                if (Utils.CopyCachedMod(modInfoDatas[i]))
                                {
                                    continue;
                                }
                                if (modInfoDatas[i].downloadThread != 0)
                                {
                                    await MultithreadDownloadMod(client, modInfoDatas, i, address, modInfoDatas[i].downloadThread);
                                    continue;
                                }
                                await DownloadMod(client, modInfoDatas, i, address);
                            }
                        }
                        SettingsManager.WillEnterServer = ep.ToString();
                        SettingsManager.WillEnterServerPwd = pwd ?? string.Empty;
                        SettingsManager.SaveSettings();
                        GameRestarter.RestartGame();
                    }
                }
                catch (Exception ex)
                {
                    DialogsManager.HideAllDialogs();
                    DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Error, ex.Message, LanguageControl.Ok, null, null));
                }
            }
        }

        public static async Task DownloadMod(HttpClient client, List<ModInfoData> modInfoDatas, int index, string serverAddress)
        {
            var modInfoData = modInfoDatas[index];
            string address = !string.IsNullOrEmpty(modInfoDatas[index].modUrl)
                            ? modInfoDatas[index].modUrl
                            : serverAddress + modInfoData.modMd5 + "/";

            using (var responseStream = await client.GetStreamAsync(address))
            using (var fileStream = new FileStream(Path.Combine(Utils.ModFileDirectory, modInfoData.modName), FileMode.Create, FileAccess.Write, FileShare.None, 8192))
            {
                var buffer = new byte[8192];
                long totalRead = 0;
                int read;
                while ((read = await responseStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await fileStream.WriteAsync(buffer, 0, read);
                    totalRead += read;
                    UpdateDownloadProcess(modInfoDatas, index, totalRead);
                }
            }
        }


        public static async Task MultithreadDownloadMod(HttpClient client, List<ModInfoData> modInfoDatas, int index, string serverAddress, int maxThread)
        {
            var modInfoData = modInfoDatas[index];
            string address = !string.IsNullOrEmpty(modInfoDatas[index].modUrl)
                            ? modInfoDatas[index].modUrl
                            : serverAddress + modInfoData.modMd5 + "/";

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(address);
            request.Method = "GET";

            var response = request.GetResponse();
            int fileSize = (int)response.ContentLength;
            response.Close();

            long partSize = fileSize / maxThread;

            var downloadTasks = new Task[maxThread];
            var downloadByte = new ConcurrentDictionary<int, byte[]>();
            long totalRead = 0;

            for (int i = 0; i < maxThread; i++)
            {
                int partNumber = i;
                downloadTasks[i] = Task.Run(async () =>
                {
                    long startByte = partNumber * partSize;
                    long endByte = (partNumber == maxThread - 1) ? fileSize - 1 : startByte + partSize - 1;
                    var request1 = new HttpRequestMessage(HttpMethod.Get, address);
                    request1.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(startByte, endByte);
                    var partResponse = await client.SendAsync(request1, HttpCompletionOption.ResponseHeadersRead);
                    using (var partStream = await partResponse.Content.ReadAsStreamAsync())
                    {
                        using (var memoryStream = new MemoryStream())
                        {
                            var buffer = new byte[8192];
                            int read;
                            while ((read = await partStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                            {
                                await memoryStream.WriteAsync(buffer, 0, read);
                                Interlocked.Add(ref totalRead, read);
                                UpdateDownloadProcess(modInfoDatas, index, totalRead);
                            }
                            downloadByte[partNumber] = memoryStream.ToArray();
                        }
                    }

                });
            }

            await Task.WhenAll(downloadTasks);
            using (var fileStream = new FileStream(Path.Combine(Utils.ModFileDirectory, modInfoData.modName), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                for (int i = 0; i < downloadByte.Count; i++)
                {
                    fileStream.Write(downloadByte[i], 0, downloadByte[i].Length);
                }
            }

        }

        public static void UpdateDownloadProcess(List<ModInfoData> modInfoDatas, int index, long downloadedByteCount)
        {
            double downloadedM = downloadedByteCount / (1024.0 * 1024.0);
            double fileSizeM = modInfoDatas[index].modSize / (1024.0 * 1024.0);

            BusyDialog.LargeMessage =
                $"正在下载模组{modInfoDatas[index].modName}" +
                $"({index}/{modInfoDatas.Count})";
            BusyDialog.SmallMessage =
                $"{(downloadedM / fileSizeM) * 100:0.00}% - " +
                $"({downloadedM:0.00}MB/{fileSizeM:0.00}MB)";
        }
    }
}