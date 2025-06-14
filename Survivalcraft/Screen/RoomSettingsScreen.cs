using System;
using System.Linq;
using System.Threading.Tasks;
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
        private BevelledButtonWidget m_publicFindButton;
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

#if DESKTOP
        private BevelledButtonWidget m_frpNodeButton;
        private FrpNode m_selectedFrpNode;
#endif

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



        public RoomSettingsScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/RoomSettingsScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_worldNameLabel = Children.Find<LabelWidget>("WorldName");
            m_roomPasswordTextBox = Children.Find<TextBoxWidget>("RoomPassword");
            m_relayServerButton = Children.Find<BevelledButtonWidget>("RelayServer");
            m_publicFindButton = Children.Find<BevelledButtonWidget>("PublicFind");
            m_serverSettingsButton = Children.Find<BevelledButtonWidget>("ServerSettings");
            m_worldSettingsButton = Children.Find<BevelledButtonWidget>("WorldSettings");
            m_createRoomButton = Children.Find<BevelledButtonWidget>("CreateRoom");
            m_backButton = Children.Find<BevelledButtonWidget>("TopBar.Back");
            m_errorLabel = Children.Find<LabelWidget>("Error");
            m_descriptionLabel = Children.Find<LabelWidget>("Description");

#if DESKTOP
            // 初始化FRP节点选择（仅Windows平台）
            InitializeFrpControls();
#endif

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

            if (m_publicFindButton.IsClicked)
            {
                OnPublicFindClicked();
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

#if DESKTOP
            if (m_frpNodeButton?.IsClicked == true)
            {
                OnFrpNodeClicked();
            }
#endif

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
            m_publicFindButton.Text = m_isPublic ? "是" : "否";

#if DESKTOP
            // 更新FRP节点按钮
            if (m_frpNodeButton != null)
            {
                m_frpNodeButton.Text = m_selectedFrpNode?.Name ?? "选择FRP节点";
            }
#endif

            // 清除错误信息
            m_errorLabel.Text = string.Empty;
        }

#if DESKTOP
        private void InitializeFrpControls()
        {
            try
            {
                // 尝试找到FRP节点按钮（如果UI中有的话）
                m_frpNodeButton = Children.Find<BevelledButtonWidget>("FrpNode", false);

                // 初始化FRP节点列表
                Task.Run(async () => {
                    await FrpNodes.TestAllNodesPing();
                    m_selectedFrpNode = FrpNodes.GetBestNode();

                    // 在主线程更新UI
                    Engine.Dispatcher.Dispatch(() => UpdateUI());
                });
            }
            catch (Exception ex)
            {
                Log.Warning($"初始化FRP控件失败: {ex.Message}");
            }
        }

        private void OnFrpNodeClicked()
        {
            var availableNodes = FrpNodes.GetAvailableNodes();
            if (availableNodes.Length == 0)
            {
                DialogsManager.ShowDialog(null, new MessageDialog(
                    "无可用节点",
                    "当前没有可用的FRP节点，请检查网络连接。",
                    "确定",
                    null,
                    null
                ));
                return;
            }

            var nodeNames = availableNodes.Select(n => n.ToString()).ToArray();

            DialogsManager.ShowDialog(null, new ListSelectionDialog(
                "选择FRP节点",
                nodeNames,
                70f,
                (object item) => (string)item,
                (object item) => {
                    var selectedName = (string)item;
                    m_selectedFrpNode = availableNodes.FirstOrDefault(n => n.ToString() == selectedName);
                    UpdateUI();
                }
            ));
        }
#endif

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

        private void OnPublicFindClicked()
        {
            m_isPublic = !m_isPublic;
            UpdateUI();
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
                try
                {
                    // WorldOptionsScreen期望的参数：WorldSettings, bool isExistingWorld
                    ScreensManager.SwitchScreen("WorldOptions", m_worldInfo.WorldSettings, true);
                }
                catch (Exception ex)
                {
                    Log.Error($"打开世界设置失败: {ex.Message}");
                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "错误",
                        $"无法打开世界设置：{ex.Message}",
                        "确定",
                        null,
                        null
                    ));
                }
            }
        }

        private async void OnCreateRoomClicked()
        {
            if (m_worldInfo == null)
            {
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "未选择世界", "确定", null, null));
                return;
            }

            // 如果是公开房间，检查是否需要下载frpc.exe
            if (FrpResourceManager.NeedsDownload())
            {
                Log.Information("需要下载frpc.exe");

                // 显示下载对话框
                bool downloadSuccess = await FrpDownloadDialog.ShowAndDownloadAsync();

                if (!downloadSuccess)
                {
                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "下载失败",
                        "无法下载FRP工具，无法创建公开房间。\n\n您可以：\n1. 检查网络连接后重试\n2. 创建私有房间（仅限局域网）",
                        "确定",
                        null,
                        null
                    ));
                    return;
                }
            }

            // 显示忙碌对话框
            var busyDialog = new BusyDialog("正在创建房间", "请稍候...");
            DialogsManager.ShowDialog(null, busyDialog);

            try
            {
                // 设置局域网连接允许
                SettingsManager.AllowLanConnection = true;

                // 创建房间设置
                var settings = new RoomCreationSettings
                {
                    RoomName = m_worldInfo.WorldSettings.Name,
                    Password = string.IsNullOrWhiteSpace(m_roomPasswordTextBox.Text) ? null : m_roomPasswordTextBox.Text,
                    MaxPlayers = m_worldInfo.WorldSettings.MaxOnlinePlayerCount,
                    IsPublic = m_isPublic,
                    RelayServer = m_selectedRelayServer,
                    WorldSettings = $"游戏模式: {m_worldInfo.WorldSettings.GameMode}, 环境: {m_worldInfo.WorldSettings.EnvironmentBehaviorMode}",
#if DESKTOP
                    PreferredFrpNode = m_selectedFrpNode
#endif
                };

                // 使用新的房间管理器创建房间
                var result = await RoomManager.CreateRoom(settings);

                // 隐藏忙碌对话框
                DialogsManager.HideDialog(busyDialog);

                if (result.Success)
                {
                    // 设置房间创建标记，用于GameMenuDialog判断返回位置
                    SettingsManager.IsRoomCreated = true;

                    // 显示房间创建成功信息
                    string successMessage = $"房间名称: {result.Room.RoomName}\n";

                    if (result.Room.PublicEndPoint != null)
                    {
                        successMessage += $"连接方式: {GetConnectionMethodText(result.Room.ConnectionMethod)}\n";
                        successMessage += $"公网地址: {result.Room.PublicEndPoint}\n";
                        successMessage += "其他玩家可通过此地址连接";
                    }
                    else
                    {
                        successMessage += $"局域网地址: {result.Room.LocalEndPoint}\n";
                        successMessage += $"除局域网以外的玩家无法通过此地址连接";
                    }

                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "房间创建成功",
                        successMessage,
                        "进入游戏",
                        null,
                        (button) => {
                            // 进入游戏
                            DialogsManager.HideAllDialogs();
                            ScreensManager.SwitchScreen("GameLoading", m_worldInfo, null);
                        }
                    ));
                }
                else
                {
                    // 显示详细的错误日志
                    string errorDetails = $"{result.ErrorMessage}";

                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "创建房间失败",
                        errorDetails,
                        "确定",
                        null,
                        (txt) => {
                            CommonLib.Net.StopImmediate();
                        }
                    ));
                }
            }
            catch (Exception ex)
            {
                // 隐藏忙碌对话框
                DialogsManager.HideDialog(busyDialog);

                // 显示详细的异常信息
                string errorDetails = $"创建房间时发生异常：{ex.Message}";
                errorDetails += $"\n\n异常类型：{ex.GetType().Name}";
                if (ex.InnerException != null)
                {
                    errorDetails += $"\n内部异常：{ex.InnerException.Message}";
                }

                Log.Error($"创建房间失败: {ex}");

                DialogsManager.ShowDialog(null, new MessageDialog(
                    "创建房间异常",
                    errorDetails,
                    "确定",
                    null,
                    null
                ));
            }
        }

        private string GetConnectionMethodText(ConnectionMethod method)
        {
            switch (method)
            {
                case ConnectionMethod.Direct:
                    return "直连";
                case ConnectionMethod.FRP:
                    return "FRP穿透";
                case ConnectionMethod.Relay:
                    return "服务器中继";
                default:
                    return "未知";
            }
        }

        private void OnBackClicked()
        {
            ScreensManager.SwitchScreen("CreateRoomWorldSelect");
        }
    }
}
