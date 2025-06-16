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
        public Guid ToClientID { get; set; } // 新增属性

        public OpenCreativeModePackage()
        {
            Log.Debug("OpenCreativeModePackage: 构造函数被调用");
            OpenCreative = string.Empty;
        }

        public OpenCreativeModePackage(string opencreative, Guid toClientID)
        {
            Log.Debug("OpenCreativeModePackage: 带参数的构造函数被调用");
            OpenCreative = opencreative ?? string.Empty;
            ToClientID = toClientID;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            Log.Debug("OpenCreativeModePackage: 开始序列化数据");
            writer.Write(OpenCreative);
            writer.Write(ToClientID); // 序列化 ToClientID
            Log.Debug("OpenCreativeModePackage: 序列化完成");
        }

        public void ReadData(PackageStreamReader reader)
        {
            Log.Debug("OpenCreativeModePackage: 开始反序列化数据");
            OpenCreative = reader.ReadString();
            ToClientID = reader.ReadGuid(); // 反序列化 ToClientID
            Log.Debug($"OpenCreativeModePackage: 反序列化完成，OpenCreative: {OpenCreative}, ToClientID: {ToClientID}");
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            Log.Debug("OpenCreativeModePackage: 开始处理数据包");
            if (isServer)
            {
                Log.Debug("OpenCreativeModePackage: 服务器端不需要处理这个包");
                return;
            }

            var client = CommonLib.Net.Self;
            if (client == null || client.GUID != ToClientID)
            {
                Log.Warning($"OpenCreativeModePackage: 数据包不是为当前客户端发送的，ToClientID: {ToClientID}, 当前客户端 GUID: {client?.GUID}");
                return;
            }

            if (client.PlayerData == null)
            {
                Log.Error("OpenCreativeModePackage: PlayerData is null.");
                return;
            }

            if (client.PlayerData.ComponentPlayer == null)
            {
                Log.Error("OpenCreativeModePackage: ComponentPlayer is null.");
                return;
            }

            var componentPlayer = client.PlayerData.ComponentPlayer;
            if (componentPlayer.ComponentGui == null)
            {
                Log.Error("OpenCreativeModePackage: ComponentGui is null.");
                return;
            }

            try
            {
                componentPlayer.ComponentGui.ModalPanelWidget = new CreativeInventoryWidget(componentPlayer.Entity);
                Log.Information("OpenCreativeModePackage: 创造模式界面已打开。");
            }
            catch (Exception ex)
            {
                Log.Error($"OpenCreativeModePackage: 打开创造模式界面时发生异常: {ex.Message}");
            }
        }
    }
}
