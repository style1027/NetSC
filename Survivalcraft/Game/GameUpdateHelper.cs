using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using Engine;
using Newtonsoft.Json;
using System.Xml.Linq;

namespace Game
{
    public static class GameUpdateHelper
    {
        public static void CheckGameUpdate()
        {
            if (SettingsManager.RejectedUpdateCount >= 3)
            {
                return;
            }
#pragma warning disable CS4014 
            // 不等待这个方法完成
            CheckForUpdatesAsync();
#pragma warning restore CS4014
        }

        private static async Task CheckForUpdatesAsync()
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string checkUpdateUrl = "http://schelper.trk34.top:34340" + "/com/updatehelper?version=" + ProjectNet.Server_Version;
                    HttpResponseMessage response = await client.GetAsync(checkUpdateUrl);
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();
                    UpdateInformation result = JsonConvert.DeserializeObject<UpdateInformation>(responseBody);
                    if (result.NoRelease)
                    {
                        DialogsManager.ShowDialog(null, new MessageDialog("错误", "本版本未开放", LanguageControl.Ok, null, delegate (MessageDialogButton button)
                        {
                            Environment.Exit(0);
                        }));
                        return;
                    }
                    if (result.NeedUpdate)
                    {
                        string fName = "GameUpdateHelper";
                        MessageDialog dialog = null;
                        dialog = new MessageDialog(LanguageControl.Get(fName, 1), result.UpdateMessage, LanguageControl.Get("Usual", "yes"), LanguageControl.Get("Usual", "no"), delegate (MessageDialogButton button)
                        {
                            if (button == MessageDialogButton.Button1)
                            {
                                WebBrowserManager.LaunchBrowser(result.UpdateUrl);
                                DialogsManager.HideDialog(dialog);
                            }
                            else
                            {
                                DialogsManager.HideDialog(dialog);
                                SettingsManager.RejectedUpdateCount++;
                            }
                        })
                        {
                            AutoHide = false
                        };
                        DialogsManager.ShowDialog(null, dialog);
                    }
                }
            }
            catch
            {
                Log.Information("未获取到更新信息");
            }
        }
    }

    public class UpdateInformation
    {
        public bool NeedUpdate { get; set; }
        public bool NoRelease { get; set; }
        public string UpdateMessage { get; set; }
        public string UpdateUrl { get; set; }
    }
}