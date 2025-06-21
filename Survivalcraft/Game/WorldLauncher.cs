using Engine;
using System;

namespace Game
{
    public class WorldLauncher
    {
        public static void StartWorldByIndex(int index)
        {
            try
            {
                // 先进入PlayScreen
                ScreensManager.SwitchScreen("Play");
                PlayScreen playScreen =
                    ScreensManager.FindScreen<PlayScreen>();
                // 更新worldlist
                WorldsManager.UpdateWorldsList();
                playScreen.Play(WorldsManager.WorldInfos[index]);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }
}
