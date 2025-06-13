using System;
using System.Xml.Linq;
using Engine;
using Game;
using Game.NetWork;

namespace Game
{
    public class RoomSettingsScreen : Screen
    {
        // UI组件
        private LabelWidget m_worldNameLabel;
        private TextBoxWidget m_roomPasswordTextBox;
        private BevelledButtonWidget m_relayServerButton;
        private BevelledButtonWidget m_publicAccessButton;
        private BevelledButtonWidget m_maxPlayersButton;
        private BevelledButtonWidget m_serverSettingsButton;
        private BevelledButtonWidget m_worldSettingsButton;
        private BevelledButtonWidget m_createRoomButton;
        private BevelledButtonWidget m_backButton;
        private LabelWidget m_errorLabel;
        private LabelWidget m_descriptionLabel;

        // 数据
        private WorldInfo m_worldInfo;
        private string m_selectedRelayServer = "自动选择";
        private bool m_isPublic = true;
        private int m_maxPlayers = 8;

        // 中转服务器选项
        private readonly string[] m_relayServerOptions = {
            "自动选择",
            "北京服务器",
            "上海服务器", 
            "广州服务器",
            "香港服务器",
            "美国西部",
            "美国东部",
            "欧洲服务器"
        };

        // 最大人数选项
        private readonly int[] m_maxPlayersOptions = { 2, 4, 6, 8, 10, 12, 16, 20 };

        public RoomSettingsScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/RoomSettingsScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_worldNameLabel = Children.Find<LabelWidget>("WorldName");
            m_roomPasswordTextBox = Children.Find<TextBoxWidget>("RoomPassword");
            m_relayServerButton = Children.Find<BevelledButtonWidget>("RelayServer");
            m_publicAccessButton = Children.Find<BevelledButtonWidget>("PublicAccess");
            m_maxPlayersButton = Children.Find<BevelledButtonWidget>("MaxPlayers");
            m_serverSettingsButton = Children.Find<BevelledButtonWidget>("ServerSettings");
            m_worldSettingsButton = Children.Find<BevelledButtonWidget>("WorldSettings");
            m_createRoomButton = Children.Find<BevelledButtonWidget>("CreateRoom");
            m_backButton = Children.Find<BevelledButtonWidget>("TopBar.Back");
            m_errorLabel = Children.Find<LabelWidget>("Error");
            m_descriptionLabel = Children.Find<LabelWidget>("Description");

            // 初始化界面
            UpdateUI();
        }

        public void Initialize(WorldInfo worldInfo)
        {
            m_worldInfo = worldInfo;
            m_worldNameLabel.Text = worldInfo.WorldSettings.Name;
            m_descriptionLabel.Text = $"为世界 \"{worldInfo.WorldSettings.Name}\" 配置房间设置";
            UpdateUI();
        }

        public override void Update()
        {
            // 处理按钮点击
            if (m_relayServerButton.IsClicked)
            {
                OnRelayServerClicked();
            }

            if (m_publicAccessButton.IsClicked)
            {
                OnPublicAccessClicked();
            }

            if (m_maxPlayersButton.IsClicked)
            {
                OnMaxPlayersClicked();
            }

            if (m_serverSettingsButton.IsClicked)
            {
                OnServerSettingsClicked();
            }

            if (m_worldSettingsButton.IsClicked)
            {
                OnWorldSettingsClicked();
            }

            if (m_createRoomButton.IsClicked)
            {
                OnCreateRoomClicked();
            }

            // 处理返回按钮和输入事件
            if (m_backButton.IsClicked || Input.Back || Input.Cancel)
            {
                OnBackClicked();
            }
        }

        private void UpdateUI()
        {
            // 更新按钮文本
            m_relayServerButton.Text = m_selectedRelayServer;
            m_publicAccessButton.Text = m_isPublic ? "是" : "否";
            m_maxPlayersButton.Text = m_maxPlayers.ToString();

            // 清除错误信息
            m_errorLabel.Text = string.Empty;
        }

        private void OnRelayServerClicked()
        {
            // 显示中转服务器选择对话框
            DialogsManager.ShowDialog(null, new ListSelectionDialog(
                "选择中转服务器",
                m_relayServerOptions,
                70f,
                (object item) => (string)item,
                (object item) => {
                    m_selectedRelayServer = (string)item;
                    UpdateUI();
                }
            ));
        }

        private void OnPublicAccessClicked()
        {
            m_isPublic = !m_isPublic;
            UpdateUI();
        }

        private void OnMaxPlayersClicked()
        {
            // 显示最大人数选择对话框
            string[] options = new string[m_maxPlayersOptions.Length];
            for (int i = 0; i < m_maxPlayersOptions.Length; i++)
            {
                options[i] = m_maxPlayersOptions[i].ToString();
            }

            DialogsManager.ShowDialog(null, new ListSelectionDialog(
                "选择最大人数",
                options,
                70f,
                (object item) => (string)item,
                (object item) => {
                    m_maxPlayers = int.Parse((string)item);
                    UpdateUI();
                }
            ));
        }

        private void OnServerSettingsClicked()
        {
            // 跳转到服务器配置界面
            if (m_worldInfo != null)
            {
                ScreensManager.SwitchScreen("ServerConfig", m_worldInfo.DirectoryName, m_worldInfo.WorldSettings);
            }
        }

        private void OnWorldSettingsClicked()
        {
            // 跳转到世界选项界面
            if (m_worldInfo != null)
            {
                ScreensManager.SwitchScreen("WorldOptions", m_worldInfo.DirectoryName, m_worldInfo.WorldSettings);
            }
        }

        private void OnCreateRoomClicked()
        {
            if (m_worldInfo == null)
            {
                m_errorLabel.Text = "未选择世界";
                return;
            }

            // 实现创建房间逻辑 - 模拟局域网联机
            try
            {
                // 设置局域网连接允许
                SettingsManager.AllowLanConnection = true;

                // 启动服务器并进入游戏
                if (CommonLib.StartServer())
                {
                    // 设置房间创建标记，用于GameMenuDialog判断返回位置
                    SettingsManager.IsRoomCreated = true;

                    // 直接进入游戏加载界面
                    DialogsManager.HideAllDialogs();
                    ScreensManager.SwitchScreen("GameLoading", m_worldInfo, null);
                }
                else
                {
                    m_errorLabel.Text = "创建房间失败：端口被占用";
                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "错误",
                        "创建房间失败：端口被占用\n请检查网络设置或稍后重试",
                        "确定",
                        null,
                        (txt) => {
                            CommonLib.Net.StopImmediate();
                            DialogsManager.HideAllDialogs();
                        }
                    ));
                }
            }
            catch (Exception ex)
            {
                m_errorLabel.Text = $"创建房间失败：{ex.Message}";
                Log.Error($"创建房间失败: {ex}");
            }
        }

        private void OnBackClicked()
        {
            ScreensManager.SwitchScreen("CreateRoomWorldSelect");
        }
    }
}
