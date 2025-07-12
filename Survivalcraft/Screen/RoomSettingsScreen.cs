using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Engine;
using Game;
using Game.NetWork;
using Newtonsoft.Json;

namespace Game
{
    /// <summary>
    /// 云端中转服务器信息
    /// </summary>
    public class CloudRelayServerInfo
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("address")]
        public string Address { get; set; }

        [JsonProperty("port")]
        public int Port { get; set; }

        [JsonProperty("bandwidth_percentage")]
        public float BandwidthPercentage { get; set; } = 0;

        /// <summary>
        /// 获取显示名称
        /// </summary>
        public string GetDisplayName()
        {
            return Name ?? "未知服务器";
        }

        /// <summary>
        /// 获取完整地址
        /// </summary>
        public string GetFullAddress()
        {
            return Address ?? "";
        }

        /// <summary>
        /// 获取带宽使用率显示文本
        /// </summary>
        public string GetBandwidthText()
        {
            return $"带宽使用率 {BandwidthPercentage:F1}%";
        }

        /// <summary>
        /// 获取带宽使用率颜色
        /// </summary>
        public Color GetBandwidthColor()
        {
            if (BandwidthPercentage < 30) return Color.Green;      // 低使用率 - 绿色
            if (BandwidthPercentage < 60) return Color.Yellow;     // 中等使用率 - 黄色
            if (BandwidthPercentage < 80) return Color.Orange;     // 高使用率 - 橙色
            return Color.Red;                                      // 很高使用率 - 红色
        }

        /// <summary>
        /// 获取服务器状态文本（基于带宽使用率）
        /// </summary>
        public string GetStatusText()
        {
            if (BandwidthPercentage < 30) return "空闲";
            if (BandwidthPercentage < 60) return "正常";
            if (BandwidthPercentage < 80) return "繁忙";
            return "拥挤";
        }

        /// <summary>
        /// 获取状态颜色
        /// </summary>
        public Color GetStatusColor()
        {
            return GetBandwidthColor();
        }

        /// <summary>
        /// 获取详细显示文本（多行格式）
        /// </summary>
        public string GetDetailedDisplayText()
        {
            var lines = new List<string>();

            // 第一行：服务器名称
            lines.Add(GetDisplayName());

            // 第二行：状态和带宽使用率
            var statusInfo = new List<string>();
            statusInfo.Add(GetStatusText());
            statusInfo.Add(GetBandwidthText());

            if (statusInfo.Count > 0)
                lines.Add(string.Join(" | ", statusInfo));

            // 第三行：服务器地址
            if (!string.IsNullOrEmpty(Address))
                lines.Add($"地址: {GetFullAddress()}");

            return string.Join("\n", lines);
        }

        /// <summary>
        /// 转换为字符串（用于存储选择的服务器）
        /// </summary>
        public override string ToString()
        {
            return GetDisplayName();
        }
    }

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
            // 显示加载对话框
            var busyDialog = new BusyDialog("正在刷新中转服务器列表", "正在从云端获取最新的中转服务器信息...");
            DialogsManager.ShowDialog(null, busyDialog);

            // 异步加载云端中转服务器列表
            Task.Run(async () => {
                try
                {
                    Log.Information("用户点击中转服务器选择，开始刷新云端服务器列表");

                    // 从云端刷新中转服务器列表
                    var relayServers = await LoadRelayServersFromCloud();

                    // 在主线程更新UI
                    Engine.Dispatcher.Dispatch(() => {
                        try
                        {
                            // 关闭加载对话框
                            DialogsManager.HideDialog(busyDialog);

                            // 显示服务器选择对话框
                            ShowRelayServerSelectionDialog(relayServers);
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"显示中转服务器选择对话框失败: {ex.Message}");
                            DialogsManager.HideDialog(busyDialog);
                            ShowErrorDialog("显示服务器列表失败", ex.Message);
                        }
                    });
                }
                catch (Exception ex)
                {
                    Log.Error($"刷新中转服务器失败: {ex.Message}");

                    // 在主线程显示错误
                    Engine.Dispatcher.Dispatch(() => {
                        DialogsManager.HideDialog(busyDialog);
                        ShowErrorDialog("刷新服务器失败", $"无法从云端刷新中转服务器: {ex.Message}");
                    });
                }
            });
        }

        private async Task<CloudRelayServerInfo[]> LoadRelayServersFromCloud()
        {
            // 使用CloudServerConfig的URL配置
            string apiUrl = Game.CloudServerConfig.GetSelectedApiUrl();
            string relayServersUrl = apiUrl + "/relay/servers";

            Log.Information($"从云端刷新中转服务器列表: {relayServersUrl}");

            var tcs = new TaskCompletionSource<CloudRelayServerInfo[]>();

            try
            {
                WebManager.Get(relayServersUrl, null, null, new CancellableProgress(),
                    (data) =>
                    {
                        try
                        {
                            var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
                            string jsonContent = streamReader.ReadToEnd();

                            Log.Information($"收到云端中转服务器数据: {jsonContent.Length} 字符");

                            // 解析JSON数据 - 期望是对象数组
                            var relayServers = JsonConvert.DeserializeObject<CloudRelayServerInfo[]>(jsonContent);

                            if (relayServers != null && relayServers.Length > 0)
                            {
                                // 验证和清理数据
                                var validServers = relayServers.Where(s =>
                                    s.Id > 0 &&
                                    !string.IsNullOrEmpty(s.Name) &&
                                    !string.IsNullOrEmpty(s.Address) &&
                                    s.Port > 0
                                ).ToArray();

                                Log.Information($"成功刷新 {validServers.Length} 个有效的云端中转服务器");
                                foreach (var server in validServers)
                                {
                                    Log.Verbose($"  ID:{server.Id} {server.GetDisplayName()}: {server.GetFullAddress()} (带宽使用率: {server.BandwidthPercentage:F1}%)");
                                }

                                tcs.SetResult(validServers);
                            }
                            else
                            {
                                Log.Warning("云端API返回空的中转服务器列表");
                                tcs.SetResult(new CloudRelayServerInfo[0]);
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"解析云端中转服务器数据失败: {ex.Message}");
                            tcs.SetException(ex);
                        }
                    },
                    (error) =>
                    {
                        Log.Error($"获取云端中转服务器失败: {error.Message}");
                        tcs.SetException(error);
                    });
            }
            catch (Exception ex)
            {
                Log.Error($"请求云端中转服务器异常: {ex.Message}");
                tcs.SetException(ex);
            }

            return await tcs.Task;
        }

        private void ShowRelayServerSelectionDialog(CloudRelayServerInfo[] relayServers)
        {
            if (relayServers.Length == 0)
            {
                ShowErrorDialog("无可用服务器",
                    "无法从云端获取中转服务器列表。\n\n可能的原因：\n" +
                    "• 网络连接问题\n" +
                    "• 云端服务器暂时不可用\n" +
                    "• API地址配置错误\n\n" +
                    "请检查网络连接后重试。");
                return;
            }

            Log.Information($"显示中转服务器选择对话框，共 {relayServers.Length} 个服务器");

            // 创建详细显示信息数组
            var detailedDisplayTexts = relayServers.Select(s => s.GetDetailedDisplayText()).ToArray();

            DialogsManager.ShowDialog(null, new ListSelectionDialog(
                "选择中转服务器",
                relayServers, // 直接传递服务器对象而不是字符串
                90f, // 增加高度以容纳更多信息
                (object item) => {
                    // 自定义Widget工厂，创建左对齐的标签
                    var server = (CloudRelayServerInfo)item;
                    return new LabelWidget
                    {
                        Text = server.GetDetailedDisplayText(),
                        HorizontalAlignment = WidgetAlignment.Near, // 左对齐
                        VerticalAlignment = WidgetAlignment.Center,
                        WordWrap = false
                    };
                },
                (object item) => {
                    var selectedServer = (CloudRelayServerInfo)item;

                    // 存储选择的服务器信息
                    m_selectedRelayServer = selectedServer.GetDisplayName();
                    Log.Information($"用户选择中转服务器: ID:{selectedServer.Id} {selectedServer.GetDisplayName()} " +
                                  $"({selectedServer.GetFullAddress()}) " +
                                  $"状态: {selectedServer.GetStatusText()} " +
                                  $"带宽使用率: {selectedServer.BandwidthPercentage:F1}%");

                    UpdateUI();
                }
            ));
        }

        private void ShowErrorDialog(string title, string message)
        {
            DialogsManager.ShowDialog(null, new MessageDialog(
                title,
                message,
                "确定",
                null,
                null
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
            ScreensManager.SwitchScreen("NewNetPlay");
        }
    }
}
