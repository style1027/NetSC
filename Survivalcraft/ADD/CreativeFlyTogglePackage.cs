/*using System;
using Engine;
using Game.NetWork.Packages;

namespace Game.NetWork.Packages
{
    public class CreativeFlyTogglePackage : IPackage
    {
        public byte ID => (byte)PackageType.CreativeFlyToggle;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public bool IsFlightEnabled { get; set; }

        public CreativeFlyTogglePackage()
        {
        }

        public CreativeFlyTogglePackage(bool isFlightEnabled)
        {
            IsFlightEnabled = isFlightEnabled;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(IsFlightEnabled);
        }

        public void ReadData(PackageStreamReader reader)
        {
            IsFlightEnabled = reader.ReadBoolean();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            if (isServer)
            {
                // 服务器端不需要处理这个包
                return;
            }

            // 客户端接收到 CreativeFlyTogglePackage 后，更新飞行模式状态
            var client = CommonLib.Net.Self;
            if (client != null && client.PlayerData != null && client.PlayerData.ComponentPlayer != null)
            {
                var componentPlayer = client.PlayerData.ComponentPlayer;
                componentPlayer.ComponentLocomotion.IsCreativeFlyEnabled = IsFlightEnabled;

                // 使用 Engine.Color 的构造函数创建颜色对象
                Engine.Color messageColor = new Engine.Color(1.0f, 1.0f, 1.0f, 1.0f); // 白色

                if (IsFlightEnabled)
                {
                    componentPlayer.ComponentGui.DisplaySmallMessage("飞行模式已启用", messageColor, blinking: false, playNotificationSound: false);
                }
                else
                {
                    componentPlayer.ComponentGui.DisplaySmallMessage("飞行模式已关闭", messageColor, blinking: false, playNotificationSound: false);
                }
            }
            else
            {
                // 如果客户端或玩家数据无效，记录错误信息
                Log.Error("CreativeFlyTogglePackage: Client or PlayerData is null.");
            }
        }
    }
}
*/
