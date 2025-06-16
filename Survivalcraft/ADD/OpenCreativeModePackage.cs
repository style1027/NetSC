using System;
using Engine;
using Game.NetWork.Packages;

namespace Game.NetWork.Packages
{
    public class OpenCreativeModePackage : IPackage
    {
        public byte ID => (byte)PackageType.OpenCreativeMode;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public string OpenCreative { get; set; }
        public OpenCreativeModePackage()
        {
        }
        public OpenCreativeModePackage(string opencreative)
        {
            OpenCreative = opencreative;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(OpenCreative);
        }

        public void ReadData(PackageStreamReader reader)
        {
            OpenCreative = reader.ReadString();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            if (isServer)
            {
                // 服务器端不需要处理这个包
                return;
            }

            // 客户端接收到 OpenCreativeModePackage 后，打开创造模式界面
            var client = CommonLib.Net.Self;
            if (client != null && client.PlayerData != null && client.PlayerData.ComponentPlayer != null)
            {
                var componentPlayer = client.PlayerData.ComponentPlayer;
                if (componentPlayer.ComponentGui != null)
                {
                    componentPlayer.ComponentGui.ModalPanelWidget = new CreativeInventoryWidget(componentPlayer.Entity);
                }
            }
            else
            {
                // 如果客户端或玩家数据无效，记录错误信息
                Log.Error("OpenCreativeModePackage: Client or PlayerData is null.");
            }
        }
    }
}

