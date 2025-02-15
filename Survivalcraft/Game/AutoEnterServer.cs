using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public static class AutoEnterServer
    {
        public static void EnterServer()
        {
            if (ScreensManager.CurrentScreen.GetType().FullName.Contains("MainMenuScreen"))
            {
                if (SettingsManager.WillEnterServer != string.Empty)
                {
                    DialogsManager.HideAllDialogs();
                    CommonLib.Resolve(SettingsManager.WillEnterServer, out IPEndPoint ep);
                    ScreensManager.SwitchScreen("GameLoading", null, null, ep, SettingsManager.WillEnterServerPwd);
                    SettingsManager.WillEnterServer = string.Empty;
                    SettingsManager.WillEnterServerPwd = string.Empty;
                    SettingsManager.SaveSettings();
                }
                ScreensManager.OnEnterScreen -= EnterServer;
            }
        }
    }
}
