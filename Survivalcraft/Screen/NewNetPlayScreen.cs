using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using LiteNetLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Xml.Linq;

namespace Game
{
    public class NewNetPlayScreen : Screen
    {
        public enum ServerState
        {
            Unknown,
            Checking,
            Online,
            Offline
        }

        // 简化的服务器信息类
        public class SimpleServer
        {
            public string Name { get; set; }
            public string Address { get; set; }
            public ServerState State { get; set; } = ServerState.Unknown;
            public string Version { get; set; } = "";
            public ushort PlayerCount { get; set; } = 0;
            public ushort MaxPlayerCount { get; set; } = 0;
            public GameMode GameMode { get; set; } = GameMode.Survival;
            public float TimeOfDay { get; set; } = 0.5f;
            public Season Season { get; set; } = Season.Summer;
            public float TimeOfSeason { get; set; } = 0.5f;
            public bool IsNeedLoginCommunity { get; set; } = false;
            public bool HasPassword { get; set; } = false;
            public long Ping { get; set; } = 0;
            public bool IsFavorite { get; set; } = false;  // 是否为收藏服务器

            public override string ToString()
            {
                return Name; // 只显示名称，不显示IP地址
            }
        }

        // UI组件
        private ListPanelWidget m_serversListWidget;
        private BevelledButtonWidget m_createRoomButton;
        private BevelledButtonWidget m_addRoomButton;
        private BevelledButtonWidget m_refreshButton;

        // 服务器列表
        private List<SimpleServer> m_servers = new List<SimpleServer>();

        // 检查任务管理
        private List<Thread> m_runningTasks = new List<Thread>();

        // 窄屏模式检测
        private bool m_isNarrowScreen = false;

        // 防止多线程同时更新UI的锁
        private readonly object m_updateLock = new object();

        // 硬编码的服务器配置（JSON格式数据）
        private readonly string[] m_serverConfigs = new string[]
        {
            "{\"name\":\"[34] 原版无序2服\",\"address\":\"mc7.rhymc.com:43164\"}",
            "{\"name\":\"[34] 原版生存1服\",\"address\":\"202.189.7.167\"}",
            "{\"name\":\"[34] 假红包起床战争服务器\",\"address\":\"202.189.7.167:29000\"}",
            "{\"name\":\"[34] 原版无序1服\",\"address\":\"110.41.78.61:28907\"}",
            "{\"name\":\"[34] 变迁生存1服\",\"address\":\"103.40.14.239:28897\"}",
            "{\"name\":\"[simple][有序]高性能变迁服\",\"address\":\"1733646126:34188\"}"
        };

        // 收藏服务器持久化键名
        private const string FAVORITE_SERVERS_CONFIG_KEY = "NewNetPlayScreen_FavoriteServers";

        public NewNetPlayScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/NewNetPlayScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_serversListWidget = Children.Find<ListPanelWidget>("ServersList");
            m_createRoomButton = Children.Find<BevelledButtonWidget>("CreateRoom");
            m_addRoomButton = Children.Find<BevelledButtonWidget>("AddRoom");
            m_refreshButton = Children.Find<BevelledButtonWidget>("Refresh");

            // 设置列表项工厂
            m_serversListWidget.ItemWidgetFactory = CreateServerWidget;
            m_serversListWidget.ItemClicked = OnServerClicked;

            // 初始化服务器列表
            InitializeServersFromConfig();
        }

        // 获取季节文本的方法（与NetPlayScreen保持一致）
        private string GetSeasonText(Season season, float timeOfSeason)
        {
            string seasonName;
            switch (season)
            {
                case Season.Summer:
                    seasonName = timeOfSeason < 0.33f ? "立夏" : (timeOfSeason < 0.67f ? "盛夏" : "末夏");
                    break;
                case Season.Autumn:
                    seasonName = timeOfSeason < 0.33f ? "初秋" : (timeOfSeason < 0.67f ? "桂秋" : "深秋");
                    break;
                case Season.Winter:
                    seasonName = timeOfSeason < 0.33f ? "开冬" : (timeOfSeason < 0.67f ? "仲冬" : "腊冬");
                    break;
                case Season.Spring:
                    seasonName = timeOfSeason < 0.33f ? "新春" : (timeOfSeason < 0.67f ? "春半" : "暮春");
                    break;
                default:
                    seasonName = "未知";
                    break;
            }

            return LanguageControl.Get("SubsystemSeasons", seasonName);
        }

        private void InitializeServersFromConfig()
        {
            m_servers.Clear();

            // 停止所有正在运行的检查任务
            StopAllCheckTasks();

            // 首先加载收藏服务器
            LoadFavoriteServers();

            // 从JSON配置创建服务器列表
            foreach (string configJson in m_serverConfigs)
            {
                try
                {
                    // 简单的JSON解析（只解析name和address）
                    var config = ParseServerConfig(configJson);
                    if (config != null)
                    {
                        // 检查是否已存在相同地址的服务器（避免重复）
                        if (!m_servers.Any(s => s.Address.Equals(config.Item2, StringComparison.OrdinalIgnoreCase)))
                        {
                            var server = new SimpleServer
                            {
                                Name = config.Item1,
                                Address = config.Item2,
                                State = ServerState.Unknown,
                                IsFavorite = false // 硬编码服务器默认不是收藏
                            };
                            m_servers.Add(server);
                            Log.Information($"成功添加服务器: {server.Name} ({server.Address})");
                        }
                    }
                    else
                    {
                        Log.Error($"解析配置失败: {configJson}");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"解析服务器配置失败: {ex.Message}, 配置: {configJson}");
                }
            }
            UpdateServersList();

            // 开始逐个检查服务器
            StartServerChecking();
        }

        private Tuple<string, string> ParseServerConfig(string json)
        {
            try
            {
                // 简单的JSON解析，提取name和address
                json = json.Trim();
                if (!json.StartsWith("{") || !json.EndsWith("}"))
                {
                    Log.Error($"JSON格式错误: {json}");
                    return null;
                }

                // 移除大括号
                json = json.Substring(1, json.Length - 2);
                string name = "";
                string address = "";

                // 更精确的JSON解析
                string[] pairs = json.Split(',');
                foreach (string pair in pairs)
                {
                    string trimmedPair = pair.Trim();
                    int colonIndex = trimmedPair.IndexOf(':');

                    if (colonIndex > 0)
                    {
                        string key = trimmedPair.Substring(0, colonIndex).Trim().Trim('"');
                        string value = trimmedPair.Substring(colonIndex + 1).Trim().Trim('"');

                        if (key == "name")
                            name = value;
                        else if (key == "address")
                            address = value;
                    }
                }

                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(address))
                {
                    return new Tuple<string, string>(name, address);
                }
                else
                {
                    Log.Error($"解析失败: name='{name}', address='{address}'");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"JSON解析错误: {ex.Message}");
            }

            return null;
        }

        private void StartServerChecking()
        {
            // 逐个检查服务器，每个服务器间隔一定时间开始检查
            for (int i = 0; i < m_servers.Count; i++)
            {
                int index = i; // 捕获循环变量
                var server = m_servers[index];

                // 延迟启动检查，避免同时发起太多网络请求
                var delayedCheckThread = new Thread(() =>
                {
                    CheckServerInfo(server);
                })
                {
                    IsBackground = true
                };

                delayedCheckThread.Start();
                m_runningTasks.Add(delayedCheckThread);
            }
        }

        private void CheckServerInfo(SimpleServer server)
        {
            var listener = new EventBasedNetListener();
            var net = new NetManager(listener) { ReuseAddress = true };

            try
            {
                // 设置服务器状态为检查中，但不立即更新UI（因为检查中的服务器不显示）
                server.State = ServerState.Checking;

                net.UnconnectedMessagesEnabled = true;
                net.Start();
                bool received = false;

                if (CommonLib.Resolve(server.Address, out IPEndPoint endpoint))
                {
                    var stopwatch = Stopwatch.StartNew();

                    listener.NetworkReceiveUnconnectedEvent += (ep, reader, messageType) =>
                    {
                        if (ep.Address.Equals(endpoint.Address))
                        {
                            try
                            {
                                ServerInfoPackage serverInfoPackage = PackageManager.DecodePackage<ServerInfoPackage>(null, reader, null, null, ep);

                                // 更新服务器信息
                                server.State = ServerState.Online;
                                server.Ping = stopwatch.ElapsedMilliseconds;
                                server.PlayerCount = serverInfoPackage.m_clientCount;
                                server.MaxPlayerCount = serverInfoPackage.m_maxPlayerCount;
                                server.GameMode = serverInfoPackage.m_gameMode;
                                server.TimeOfDay = serverInfoPackage.m_timeOfDay;
                                server.Season = serverInfoPackage.Season;
                                server.TimeOfSeason = serverInfoPackage.TimeOfSeason;
                                server.HasPassword = serverInfoPackage.m_needPasswd;
                                server.IsNeedLoginCommunity = serverInfoPackage.m_needLogin;
                                server.Version = serverInfoPackage.m_version;

                                received = true;

                                // 只有在状态变为在线时才更新UI显示
                                UpdateServersList();
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"解析服务器信息包失败: {ex.Message}");
                            }
                        }
                    };

                    // 发送服务器信息请求
                    NetNode.SendWriterFromPackage(net, new IPackage[] { new ServerInfoPackage(true) }, endpoint);

                    // 等待响应，超时时间500ms
                    while (stopwatch.ElapsedMilliseconds < 500 && !received)
                    {
                        net.PollEvents();
                        Thread.Sleep(1);
                    }
                }

                // 如果没有收到响应，标记为离线
                if (!received)
                {
                    server.State = ServerState.Offline;
                    // 只有在状态变为离线时才更新UI显示
                    UpdateServersList();
                }
            }
            catch
            {
                server.State = ServerState.Offline;
                // 只有在状态变为离线时才更新UI显示
                UpdateServersList();
            }
            finally
            {
                net.Stop();
            }
        }

        private Widget CreateServerWidget(object item)
        {
            var server = (SimpleServer)item;

            var stackPanel = new StackPanelWidget
            {
                Direction = LayoutDirection.Horizontal,
                HorizontalAlignment = WidgetAlignment.Stretch,
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0),
            };

            // 智能截断服务器名称（考虑全角/半角字符）
            string displayName = TruncateServerName(server.Name);

            var nameLabel = new LabelWidget
            {
                Text = displayName,
                Color = Color.White,
                HorizontalAlignment = WidgetAlignment.Near,
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0),
                Size = new Vector2(170, 25) // 固定宽度以保持对齐
            };

            // 创建服务器详细信息字符串
            string serverInfo = "";
            if (server.State == ServerState.Online)
            {
                // 格式化玩家数量，不足10人前面补0 (例如: "03/20", "12/30")
                string playerInfo = $"{server.PlayerCount:D2}/{server.MaxPlayerCount:D2}";
                string gameModeText = LanguageControl.Get("GameMode", server.GameMode.ToString());

                if (m_isNarrowScreen)
                {
                    // 窄屏模式：不显示时间和季节
                    serverInfo = $"玩家 {playerInfo} | 模式: {gameModeText} | 延迟: {server.Ping}ms";
                }
                else
                {
                    // 宽屏模式：显示完整信息
                    string timeOfDay = SubsystemTimeOfDay.GetTimeOfDayText(server.TimeOfDay);
                    string seasonText = GetSeasonText(server.Season, server.TimeOfSeason);
                    serverInfo = $"玩家 {playerInfo} | 模式: {gameModeText} | {timeOfDay} | 季节: {seasonText} | 延迟: {server.Ping}ms";
                }
            }
            else if (server.State == ServerState.Checking)
            {
                serverInfo = "检查连接中...";
            }
            else if (server.State == ServerState.Offline)
            {
                serverInfo = "连接失败";
            }
            else
            {
                serverInfo = "等待检查";
            }

            var infoLabel = new LabelWidget
            {
                Text = serverInfo,
                Color = Color.Gray, // 保持灰色
                HorizontalAlignment = WidgetAlignment.Near, // 改为左对齐以保持对齐
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0)
            };

            // 状态显示
            string statusText = "";
            Color statusColor = Color.Gray;

            if (server.IsFavorite)
            {
                statusColor = new Color(255, 215, 0); // 金色
            }
            else
            {
                // 普通服务器
                switch (server.State)
                {
                    case ServerState.Online:
                        statusColor = Color.Green;
                        break;
                    case ServerState.Checking:
                        statusColor = Color.Yellow;
                        break;
                    case ServerState.Offline:
                        statusColor = Color.Red;
                        break;
                    default:
                        statusColor = Color.Gray;
                        break;
                }
            }

            switch (server.State)
            {
                case ServerState.Online:
                    statusText = "在线";
                    break;
                case ServerState.Checking:
                    statusText = "检查中";
                    break;
                case ServerState.Offline:
                    statusText = "离线";
                    break;
                default:
                    statusText = "未知";
                    break;
            }

            var statusLabel = new LabelWidget
            {
                Text = statusText,
                Color = statusColor,
                HorizontalAlignment = WidgetAlignment.Far,
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0),
                Size = new Vector2(80, 0) // 固定宽度以保持对齐
            };

            stackPanel.Children.Add(nameLabel);
            stackPanel.Children.Add(new CanvasWidget { Size = new Vector2(15, 0) }); // 稍微增加间距
            stackPanel.Children.Add(infoLabel);
            stackPanel.Children.Add(new CanvasWidget { Size = new Vector2(float.PositiveInfinity, 0) });
            stackPanel.Children.Add(statusLabel);

            return stackPanel;
        }

        private void OnServerClicked(object item)
        {
            var server = (SimpleServer)item;
            if (server != null)
            {
                // 如果是收藏服务器，显示管理菜单
                if (server.IsFavorite)
                {
                    ShowFavoriteServerMenu(server);
                }
                else
                {
                    // 普通服务器直接连接
                    ConnectToServer(server);
                }
            }
        }

        /// <summary>
        /// 显示收藏服务器管理菜单
        /// </summary>
        private void ShowFavoriteServerMenu(SimpleServer server)
        {
            var menuItems = new List<string> { "连接服务器", "移除收藏" };

            DialogsManager.ShowDialog(null, new ListSelectionDialog(
                $"管理收藏服务器: {server.Name}",
                menuItems.ToArray(),
                64f, // itemSize
                (object item) => (string)item, // itemToStringConverter
                delegate (object selectedItem)
                {
                    string selectedOption = (string)selectedItem;
                    switch (selectedOption)
                    {
                        case "连接服务器":
                            ConnectToServer(server);
                            break;
                        case "移除收藏":
                            RemoveFavoriteServer(server);
                            break;
                        default:
                            // 什么都不做
                            break;
                    }
                }
            ));
        }

        /// <summary>
        /// 移除收藏服务器
        /// </summary>
        private void RemoveFavoriteServer(SimpleServer server)
        {
            try
            {
                Log.Information($"移除收藏服务器: {server.Name} ({server.Address})");

                // 确认对话框
                DialogsManager.ShowDialog(null, new MessageDialog(
                    "确认移除",
                    $"确定要从收藏中移除服务器 \"{server.Name}\" 吗？",
                    "确定",
                    "取消",
                    delegate (MessageDialogButton result)
                    {
                        if (result == MessageDialogButton.Button1)
                        {
                            // 将服务器标记为非收藏
                            server.IsFavorite = false;

                            // 检查是否为用户添加的服务器（不在硬编码列表中）
                            bool isUserAdded = !IsServerInHardcodedList(server.Address);
                            if (isUserAdded)
                            {
                                // 如果是用户添加的服务器，完全移除
                                m_servers.Remove(server);
                                Log.Information($"完全移除用户添加的服务器: {server.Name}");
                            }

                            // 保存更新后的收藏列表
                            SaveFavoriteServers();

                            // 更新UI显示
                            UpdateServersList();

                            Log.Information($"已移除收藏服务器: {server.Name}");
                        }
                    }
                ));
            }
            catch (Exception ex)
            {
                Log.Error($"移除收藏服务器失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "移除收藏失败", "确定", null, null));
            }
        }

        private void CheckIsNarrowScreen()
        {
            m_isNarrowScreen = false; // 默认为宽屏模式
        }

        private void UpdateServersList()
        {
            try
            {
                // 使用锁防止多线程同时更新UI
                lock (m_updateLock)
                {
                    // 检查是否宽屏模式
                    CheckIsNarrowScreen();
                    // 只显示在线和离线状态的服务器，不显示未知和检查中状态
                    var displayServers = m_servers.Where(s => s.State == ServerState.Online || s.State == ServerState.Offline)
                                                  .OrderBy(s => s.IsFavorite ? 0 : 1) // 收藏服务器排在最前面
                                                  .ThenBy(s => s.State == ServerState.Online ? 0 : 1) // 然后按在线状态排序
                                                  .ToList();

                    // 获取当前显示的服务器列表
                    var currentItems = new List<SimpleServer>();
                    try
                    {
                        currentItems = m_serversListWidget.Items.Cast<SimpleServer>().ToList();
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"获取当前服务器列表失败: {ex.Message}");
                        currentItems = new List<SimpleServer>();
                    }

                    // 检查是否需要更新（简化比较逻辑）
                    if (IsServerListEqual(currentItems, displayServers))
                    {
                        return; // 列表相同，无需更新
                    }

                    // 完全重建列表（避免增量更新的复杂性和潜在问题）
                    Log.Information($"重建服务器列表，显示 {displayServers.Count} 个服务器");

                    m_serversListWidget.ClearItems();
                    foreach (var server in displayServers)
                    {
                        m_serversListWidget.AddItem(server);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"更新服务器列表失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 比较两个服务器列表是否相等（按地址、状态、收藏状态比较）
        /// </summary>
        private bool IsServerListEqual(List<SimpleServer> current, List<SimpleServer> target)
        {
            try
            {
                if (current.Count != target.Count)
                {
                    return false;
                }

                for (int i = 0; i < current.Count; i++)
                {
                    var currentServer = current[i];
                    var targetServer = target[i];

                    // 比较关键属性
                    if (currentServer.Address != targetServer.Address ||
                        currentServer.State != targetServer.State ||
                        currentServer.IsFavorite != targetServer.IsFavorite ||
                        currentServer.PlayerCount != targetServer.PlayerCount ||
                        currentServer.MaxPlayerCount != targetServer.MaxPlayerCount)
                    {
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Warning($"比较服务器列表失败: {ex.Message}");
                return false; // 出错时认为不相等，强制更新
            }
        }




        /// <summary>
        /// 智能截断服务器名称，考虑全角和半角字符的宽度差异
        /// 全角字符（如汉字）占用2个单位宽度，半角字符（如英文）占用1个单位宽度
        /// 最大允许16个半角字符的宽度（即8个全角字符或16个半角字符的组合）
        /// </summary>
        private string TruncateServerName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;

            const int maxWidth = 16; // 最大宽度（以半角字符为单位）
            int currentWidth = 0;
            int truncateIndex = 0;

            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                int charWidth = IsFullWidthCharacter(c) ? 2 : 1; // 全角字符占2个单位，半角字符占1个单位

                if (currentWidth + charWidth > maxWidth)
                {
                    // 超出最大宽度，在此处截断
                    truncateIndex = i;
                    break;
                }

                currentWidth += charWidth;
                truncateIndex = i + 1; // 如果没有超出，包含当前字符
            }

            // 如果需要截断，添加省略号
            if (truncateIndex < name.Length)
            {
                return name.Substring(0, truncateIndex) + "...";
            }

            return name;
        }

        /// <summary>
        /// 判断字符是否为全角字符
        /// </summary>
        private bool IsFullWidthCharacter(char c)
        {
            // Unicode范围判断全角字符
            // 中文汉字：4E00-9FFF
            // 全角标点：3000-303F
            // 全角字母数字：FF00-FFEF
            // 日文平假名：3040-309F
            // 日文片假名：30A0-30FF
            // 韩文：AC00-D7AF
            return (c >= 0x4E00 && c <= 0x9FFF) ||  // 中文汉字
                   (c >= 0x3000 && c <= 0x303F) ||  // 全角标点
                   (c >= 0xFF00 && c <= 0xFFEF) ||  // 全角字母数字
                   (c >= 0x3040 && c <= 0x309F) ||  // 日文平假名
                   (c >= 0x30A0 && c <= 0x30FF) ||  // 日文片假名
                   (c >= 0xAC00 && c <= 0xD7AF);    // 韩文
        }

        public override void Update()
        {
            base.Update();

            // 处理按钮点击
            if (m_createRoomButton.IsClicked)
            {
                OnCreateRoomClicked();
            }

            if (m_addRoomButton.IsClicked)
            {
                OnAddRoomClicked();
            }

            if (m_refreshButton.IsClicked)
            {
                OnRefreshClicked();
            }

            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                OnExitClicked();
            }
        }

        private void OnCreateRoomClicked()
        {
            // 创建房间功能 - 跳转到创建房间界面
            ScreensManager.SwitchScreen("CreateRoomWorldSelect");
        }

        private void OnAddRoomClicked()
        {
            // 添加房间功能 - 手动添加服务器地址
            ShowAddRoomDialog();
        }

        private void ShowAddRoomDialog()
        {
            // 输入服务器地址，自动补全端口号28887
            var addressDialog = new TextBoxDialog(
                "添加房间/服务器",
                "",
                100,
                delegate (string address)
                {
                    // 如果用户取消（address为null），直接返回，不显示任何提示
                    if (address == null)
                    {
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(address))
                    {
                        DialogsManager.ShowDialog(null, new MessageDialog("错误", "服务器地址不能为空", "确定", null, null));
                        return;
                    }

                    // 自动补全端口号28887
                    if (!address.Contains(":"))
                    {
                        address = address + ":28887";
                    }

                    // 直接添加服务器，使用地址作为名称
                    AddCustomServer(address, address);
                }
            );

            DialogsManager.ShowDialog(null, addressDialog);
        }



        private void OnRefreshClicked()
        {
            // 刷新功能 - 重新检查所有服务器
            StopAllCheckTasks();
            InitializeServersFromConfig();
        }

        private void OnExitClicked()
        {
            // 退出功能 - 返回主菜单
            ScreensManager.SwitchScreen("MainMenu");
        }

        private void AddCustomServer(string name, string address)
        {
            try
            {
                Log.Information($"添加收藏服务器: {name} ({address})");

                // 检查是否已存在相同地址的服务器
                var existingServer = m_servers.FirstOrDefault(s => s.Address.Equals(address, StringComparison.OrdinalIgnoreCase));
                if (existingServer != null)
                {
                    // 如果服务器已存在，将其标记为收藏并移到前面
                    if (!existingServer.IsFavorite)
                    {
                        existingServer.IsFavorite = true;
                        existingServer.Name = name; // 更新名称
                        SaveFavoriteServers(); // 保存收藏状态
                        UpdateServersList(); // 重新排序显示
                        DialogsManager.ShowDialog(null, new MessageDialog("提示", $"服务器 {address} 已添加到收藏", "确定", null, null));
                    }
                    else
                    {
                        DialogsManager.ShowDialog(null, new MessageDialog("提示", $"服务器地址 {address} 已在收藏列表中", "确定", null, null));
                    }
                    return;
                }

                // 创建新的收藏服务器
                var newServer = new SimpleServer
                {
                    Name = name,
                    Address = address,
                    State = ServerState.Unknown,
                    IsFavorite = true  // 标记为收藏服务器
                };

                // 添加到服务器列表的最前面
                m_servers.Insert(0, newServer);

                // 保存收藏服务器到持久化存储
                SaveFavoriteServers();

                // 立即开始检查新服务器
                var checkThread = new Thread(() =>
                {
                    CheckServerInfo(newServer);
                })
                {
                    IsBackground = true
                };

                checkThread.Start();
                m_runningTasks.Add(checkThread);

                // 更新UI显示
                UpdateServersList();

                Log.Information($"成功添加收藏服务器: {name} ({address})");
            }
            catch (Exception ex)
            {
                Log.Error($"添加服务器失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "添加服务器失败", "确定", null, null));
            }
        }

        private void StopAllCheckTasks()
        {
            foreach (var task in m_runningTasks)
            {
                try
                {
                    if (task.IsAlive)
                    {
                        task.Interrupt();
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"停止检查任务失败: {ex.Message}");
                }
            }
            m_runningTasks.Clear();
        }

        private void ConnectToServer(SimpleServer server)
        {
            try
            {
                // 只允许连接在线的服务器
                if (server.State != ServerState.Online)
                {
                    DialogsManager.ShowDialog(null, new MessageDialog("提示", "服务器不在线，无法连接", "确定", null, null));
                    return;
                }

                Log.Information($"尝试连接到服务器: {server.Name} ({server.Address})");

                // 解析服务器地址
                if (CommonLib.Resolve(server.Address, out IPEndPoint endpoint))
                {
                    DialogsManager.HideAllDialogs();

                    // 如果服务器需要密码，这里可以添加密码输入逻辑
                    string password = server.HasPassword ? "" : null; // 简化处理，实际应该弹出密码输入框

                    ScreensManager.SwitchScreen("GameLoading", null, null, endpoint, password);
                }
                else
                {
                    DialogsManager.ShowDialog(null, new MessageDialog("错误", "无法解析服务器地址", "确定", null, null));
                }
            }
            catch (Exception ex)
            {
                Log.Error($"连接服务器失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "连接服务器失败", "确定", null, null));
            }
        }

        public override void Enter(object[] parameters)
        {
            // 进入屏幕时刷新服务器列表
            InitializeServersFromConfig();
        }

        public override void Leave()
        {
            // 离开屏幕时的清理工作
            StopAllCheckTasks();
            base.Leave();
        }

        /// <summary>
        /// 保存收藏服务器到持久化存储
        /// </summary>
        private void SaveFavoriteServers()
        {
            try
            {
                var favoriteServers = m_servers.Where(s => s.IsFavorite).ToList();
                var favoriteData = new List<string>();

                foreach (var server in favoriteServers)
                {
                    // 使用JSON格式存储收藏服务器信息
                    var serverJson = $"{{\"name\":\"{server.Name.Replace("\"", "\\\"")}\",\"address\":\"{server.Address}\"}}";
                    favoriteData.Add(serverJson);
                }

                // 将收藏服务器列表序列化为字符串
                var favoriteServersJson = "[" + string.Join(",", favoriteData) + "]";

                // 使用ModsManager的配置系统保存
                ModsManager.SetConfig(FAVORITE_SERVERS_CONFIG_KEY, favoriteServersJson);

                Log.Information($"已保存 {favoriteServers.Count} 个收藏服务器");
            }
            catch (Exception ex)
            {
                Log.Error($"保存收藏服务器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从持久化存储加载收藏服务器
        /// </summary>
        private void LoadFavoriteServers()
        {
            try
            {
                // 从ModsManager的配置系统读取
                if (ModsManager.Configs.TryGetValue(FAVORITE_SERVERS_CONFIG_KEY, out string favoriteServersJson) &&
                    !string.IsNullOrEmpty(favoriteServersJson))
                {
                    // 简单的JSON数组解析
                    var favoriteConfigs = ParseFavoriteServersJson(favoriteServersJson);

                    foreach (var config in favoriteConfigs)
                    {
                        if (config != null)
                        {
                            var server = new SimpleServer
                            {
                                Name = config.Item1,
                                Address = config.Item2,
                                State = ServerState.Unknown,
                                IsFavorite = true
                            };
                            m_servers.Add(server);
                            Log.Information($"加载收藏服务器: {server.Name} ({server.Address})");
                        }
                    }

                    Log.Information($"已加载 {favoriteConfigs.Count} 个收藏服务器");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"加载收藏服务器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 解析收藏服务器JSON数组
        /// </summary>
        private List<Tuple<string, string>> ParseFavoriteServersJson(string json)
        {
            var result = new List<Tuple<string, string>>();

            try
            {
                // 移除首尾的方括号
                if (json.StartsWith("[") && json.EndsWith("]"))
                {
                    json = json.Substring(1, json.Length - 2);
                }

                // 简单的JSON对象分割（假设没有嵌套的逗号）
                var serverJsons = SplitJsonArray(json);

                foreach (var serverJson in serverJsons)
                {
                    var config = ParseServerConfig(serverJson);
                    if (config != null)
                    {
                        result.Add(config);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"解析收藏服务器JSON失败: {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// 分割JSON数组中的对象
        /// </summary>
        private List<string> SplitJsonArray(string json)
        {
            var result = new List<string>();
            var current = "";
            var braceCount = 0;
            var inQuotes = false;
            var escapeNext = false;

            foreach (char c in json)
            {
                if (escapeNext)
                {
                    current += c;
                    escapeNext = false;
                    continue;
                }

                if (c == '\\')
                {
                    current += c;
                    escapeNext = true;
                    continue;
                }

                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }

                if (!inQuotes)
                {
                    if (c == '{')
                    {
                        braceCount++;
                    }
                    else if (c == '}')
                    {
                        braceCount--;
                    }
                    else if (c == ',' && braceCount == 0)
                    {
                        if (!string.IsNullOrWhiteSpace(current))
                        {
                            result.Add(current.Trim());
                        }
                        current = "";
                        continue;
                    }
                }

                current += c;
            }

            if (!string.IsNullOrWhiteSpace(current))
            {
                result.Add(current.Trim());
            }

            return result;
        }

        /// <summary>
        /// 检查服务器地址是否在硬编码列表中
        /// </summary>
        private bool IsServerInHardcodedList(string address)
        {
            foreach (string configJson in m_serverConfigs)
            {
                try
                {
                    var config = ParseServerConfig(configJson);
                    if (config != null && config.Item2.Equals(address, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"检查硬编码服务器配置失败: {ex.Message}");
                }
            }
            return false;
        }
    }
}
