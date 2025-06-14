using System;
using System.Threading.Tasks;
using Engine;
using Game.NetWork.Packages;

namespace Game.NetWork.Packages
{
    public class ShowTokenMatchDialogPackage : IPackage
    {
        public byte ID => (byte)PackageType.ShowTokenMatchDialog;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public string Token { get; set; }

        public ShowTokenMatchDialogPackage()
        {
        }

        public ShowTokenMatchDialogPackage(string token)
        {
            Token = token;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(Token);
        }

        public void ReadData(PackageStreamReader reader)
        {
            Token = reader.ReadString();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            if (isServer)
            {
                // 服务器端不需要处理这个包
                return;
            }

            // 客户端接收到 ShowTokenMatchDialogPackage 后，弹出对话框
           
           // ShowTokenMatchDialog(Token);
            // 异步调用多次 ShowTokenMatchDialog，每次调用之间延迟 5 秒
            _ = ShowTokenMatchDialogMultipleTimesAsync(Token, 1, 500);
            //_ = ShowTokenMatchDialogMultipleTimesAsync(Token, 1, 5000);

        }
        private async Task ShowTokenMatchDialogMultipleTimesAsync(string token, int times, int delayMilliseconds)
        {
            for (int i = 0; i < times; i++)
            {
                await Task.Delay(delayMilliseconds); // 延迟指定的毫秒数
                ShowTokenMatchDialog(token); // 调用 ShowTokenMatchDialog 方法
            }
        }
        private void ShowTokenMatchDialog(string token)
        {

            // 创建并显示 ManipulateOfflineTokenDialog 对话框
            var dialog = new ManipulateOfflineTokenDialog();
            dialog.m_tokenTextBoxWidget.Text = token; // 设置对话框中的 Token 文本

            // 获取一个合适的容器控件（ContainerWidget），例如主界面的根控件
            var containerWidget = ScreensManager.CurrentScreen as ContainerWidget;

            // 调用 ShowDialog 方法并传递容器控件和对话框
            DialogsManager.ShowDialog(containerWidget, dialog); // 显示对话框
        }
    }
}
