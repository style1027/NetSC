using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Xml.Linq;

namespace Game
{
    public class NewNetPlayScreen : Screen
    {

        // UI组件
        private ListPanelWidget m_serversListWidget;
        private BevelledButtonWidget m_createRoomButton;
        private BevelledButtonWidget m_addRoomButton;
        private BevelledButtonWidget m_refreshButton;
        private BusyBarWidget m_progressBar;

        // 服务器列表
        private List<SimpleServer> m_servers = new List<SimpleServer>();

        // 服务器检查器
        private ServerChecker m_serverChecker;

        // 本地发现状态
        private bool m_isDiscoveringLocal = false;

        // 窄屏模式检测
        private bool m_isNarrowScreen = false;

        // 防止多线程同时更新UI的锁
        private readonly object m_updateLock = new object();

        // 批量更新控制
        private volatile bool m_batchUpdateMode = false;
        private volatile bool m_localDiscoveryCompleted = false;
        private DateTime m_batchUpdateStartTime;

        // 云端服务器列表是否已加载
        private bool m_cloudServersLoaded = false;

        // 定时更新控制
        private DateTime m_lastAutoUpdateTime;
        private const double AUTO_UPDATE_INTERVAL_SECONDS = 10.0; // 10秒自动更新一次

        // 手动刷新限制控制
        private DateTime m_lastManualRefreshTime;
        private const double MANUAL_REFRESH_INTERVAL_SECONDS = 1.0; // 1秒手动刷新限制

        // 服务器列表管理器
        private ServerListManager m_serverListManager;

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

            // 初始化服务器检查器
            m_serverChecker = new ServerChecker();
            m_serverChecker.OnServerStatusUpdated += OnServerStatusUpdated;

            // 设置列表项工厂
            m_serversListWidget.ItemWidgetFactory = CreateServerWidget;
            m_serversListWidget.ItemClicked = OnServerClicked;

            // 初始化服务器列表管理器
            m_serverListManager = new ServerListManager(m_serversListWidget);

            // 初始化定时器
            m_lastAutoUpdateTime = DateTime.Now;
            m_lastManualRefreshTime = DateTime.MinValue; // 初始化为最小值，允许第一次立即刷新

        }

        /// <summary>
        /// 初始化服务器列表（仅在进入屏幕时调用）
        /// </summary>
        private void InitializeServerList()
        {
            m_servers.Clear();
            m_cloudServersLoaded = false;

            // 停止所有正在运行的检查任务
            m_serverChecker.StopAllCheckTasks();

            // 首先加载收藏服务器（仅本地持久化）
            var favoriteServers = FavoriteServerManager.LoadFavoriteServers();
            m_servers.AddRange(favoriteServers);

            // 加载云端服务器列表（仅在初始化时）
            LoadCloudServerList();

            Log.Information($"已加载 {favoriteServers.Count} 个收藏服务器");

            // 启动指定的更新模式
            StartBatchUpdateMode();

            // 开始检查收藏服务器
            if (favoriteServers.Count > 0)
            {
                m_serverChecker.StartServerChecking(favoriteServers);
            }

            // 启动本地房间发现
            StartLocalDiscovery();
        }

        /// <summary>
        /// 刷新服务器状态（不重新加载云端列表）
        /// </summary>
        private void RefreshServerStatus()
        {
            // 停止所有正在运行的检查任务
            m_serverChecker.StopAllCheckTasks();

            Log.Information($"刷新 {m_servers.Count} 个服务器的状态");

            // 启动批量更新模式
            StartBatchUpdateMode();

            // 重新检查所有现有服务器
            if (m_servers.Count > 0)
            {
                m_serverChecker.StartServerChecking(m_servers);
            }

            // 重新启动本地房间发现
            StartLocalDiscovery();
        }

        /// <summary>
        /// 加载云端服务器列表（仅在初始化时调用）
        /// </summary>
        private void LoadCloudServerList()
        {
            // 如果已经加载过，跳过
            if (m_cloudServersLoaded)
            {
                Log.Information("云端服务器列表已加载，跳过重复加载");
                return;
            }

            Log.Information("开始从云端加载服务器列表...");

            CloudServerListLoader.LoadCloudServerList(
                onSuccess: (cloudServers) =>
                {
                    try
                    {
                        int addedCount = 0;
                        foreach (var cloudServer in cloudServers)
                        {
                            // 检查是否已存在相同地址的服务器（避免与收藏服务器重复）
                            if (!m_servers.Any(s => s.HasSameAddress(cloudServer.Address)))
                            {
                                m_servers.Add(cloudServer);
                                addedCount++;
                            }
                            else
                            {
                                // 如果服务器已存在（通常是收藏服务器），更新其名称但保持收藏状态
                                var existingServer = m_servers.FirstOrDefault(s => s.HasSameAddress(cloudServer.Address));
                                if (existingServer != null)
                                {
                                    // 更新服务器名称，但保持收藏和本地发现状态
                                    existingServer.Name = cloudServer.Name;
                                }
                            }
                        }

                        // 标记云端服务器已加载
                        m_cloudServersLoaded = true;

                        Log.Information($"云端服务器列表加载完成，新增 {addedCount} 个服务器，总计 {m_servers.Count} 个服务器");

                        // 开始检查所有服务器（包括新加载的云端服务器）
                        if (m_servers.Count > 0)
                        {
                            m_serverChecker.StartServerChecking(m_servers);
                        }

                        // 更新服务器列表显示
                        UpdateServersList();
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"处理云端服务器列表失败: {ex.Message}");
                    }
                },
                onError: (errorMessage) =>
                {
                    Log.Warning($"加载云端服务器列表失败: {errorMessage}");
                    Log.Information("将仅显示收藏服务器和本地发现的服务器");

                    // 即使云端加载失败，也要更新显示（显示收藏服务器）
                    UpdateServersList();
                }
            );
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
            string displayName = ServerDisplayHelper.TruncateServerName(server.Name);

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
            string serverInfo = ServerDisplayHelper.FormatServerInfo(server, m_isNarrowScreen);

            var infoLabel = new LabelWidget
            {
                Text = serverInfo,
                Color = Color.Gray, // 保持灰色
                HorizontalAlignment = WidgetAlignment.Near, // 改为左对齐以保持对齐
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0)
            };

            // 状态显示
            string statusText = ServerDisplayHelper.GetStatusText(server, m_isNarrowScreen);
            Color statusColor = ServerDisplayHelper.GetStatusColor(server);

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
                // 检查是否为双击（第二次点击同一个项目）
                if (m_serversListWidget.SelectedItem == item)
                {
                    ConnectToServer(server);
                }
                // 第一次点击只是选择项目，ListPanelWidget会自动设置SelectedItem
            }
        }

        private void CheckIsNarrowScreen()
        {
            m_isNarrowScreen = false; // 默认为宽屏模式
        }

        /// <summary>
        /// 获取服务器排序优先级
        /// 优先级顺序：收藏 > 本地发现 > 在线普通服务器 > 离线普通服务器
        /// </summary>
        private int GetServerSortPriority(SimpleServer server)
        {
            // 收藏服务器优先级最高
            if (server.IsFavorite)
            {
                if (server.State == ServerState.Online)
                {
                    return 1; // 在线收藏服务器
                }
                else
                {
                    return 2; // 离线收藏服务器
                }
            }

            // 本地发现服务器次之
            if (server.IsLocalDiscovered)
            {
                if (server.State == ServerState.Online)
                {
                    return 3; // 在线本地服务器
                }
                else
                {
                    // 按理来说应该没有这项的
                    return 4; // 离线本地服务器
                }
            }

            // 普通服务器最后
            if (server.State == ServerState.Online)
            {
                return 5; // 在线普通服务器
            }
            else
            {
                return 6; // 离线普通服务器
            }
        }

        private void UpdateServersList()
        {
            try
            {
                // 使用锁防止多线程同时更新UI
                lock (m_updateLock)
                {
                    PerformServerListUpdate();
                }
            }
            catch (Exception ex)
            {
                Log.Error($"更新服务器列表失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行实际的服务器列表更新
        /// </summary>
        private void PerformServerListUpdate()
        {
            // 检查是否宽屏模式
            CheckIsNarrowScreen();

            // 只显示在线和离线状态的服务器，不显示未知和检查中状态
            var displayServers = m_servers.Where(s => s.State == ServerState.Online || s.State == ServerState.Offline)
                                          .OrderBy(s => GetServerSortPriority(s)) // 按优先级排序
                                          .ToList();

            // 使用服务器列表管理器进行智能更新
            m_serverListManager.UpdateServerListSmart(displayServers);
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

            // 检查批量更新是否完成
            if (m_batchUpdateMode)
            {
                CheckBatchUpdateCompletion();
            }

            // 检查是否需要定时自动更新
            CheckAutoUpdate();

            // 更新创建房间按钮状态（动态显示收藏功能）
            UpdateCreateRoomButton();
        }

        private void UpdateCreateRoomButton()
        {
            var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;

            if (selectedServer != null)
            {
                // 有选中的服务器，改变按钮文字为收藏功能
                if (selectedServer.IsFavorite)
                {
                    // 已收藏，显示取消收藏
                    m_createRoomButton.Text = "取消收藏";
                    // 设置为红色调，表示移除操作
                    var rectangle = m_createRoomButton.Children.Find<BevelledRectangleWidget>("BevelledButton.Rectangle", false);
                    if (rectangle != null)
                    {
                        rectangle.CenterColor = new Color(250, 50, 35);
                        rectangle.BevelColor = new Color(250, 50, 35);
                    }
                }
                else
                {
                    // 未收藏，显示收藏
                    m_createRoomButton.Text = "收藏";
                    // 设置为金色调，表示收藏操作
                    var rectangle = m_createRoomButton.Children.Find<BevelledRectangleWidget>("BevelledButton.Rectangle", false);
                    if (rectangle != null)
                    {
                        rectangle.CenterColor = new Color(255, 215, 0);
                        rectangle.BevelColor = new Color(255, 215, 0);
                    }
                }
            }
            else
            {
                // 没有选中的服务器，显示原来的创建房间功能
                m_createRoomButton.Text = "创建房间";
                // 恢复原来的绿色
                var rectangle = m_createRoomButton.Children.Find<BevelledRectangleWidget>("BevelledButton.Rectangle", false);
                if (rectangle != null)
                {
                    rectangle.CenterColor = new Color(50, 150, 35);
                    rectangle.BevelColor = new Color(50, 150, 35);
                }
            }
        }

        private void OnCreateRoomClicked()
        {
            UpdateServersList();
            var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;

            if (selectedServer != null)
            {
                // 有选中的服务器，执行收藏/取消收藏操作
                if (selectedServer.IsFavorite)
                {
                    // 取消收藏
                    RemoveFavoriteServerDirect(selectedServer);
                }
                else
                {
                    // 添加到收藏
                    AddToFavoritesDirect(selectedServer);
                }
            }
            else
            {
                // 没有选中服务器，执行原来的创建房间功能
                ScreensManager.SwitchScreen("CreateRoomWorldSelect");
            }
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

        /// <summary>
        /// 处理服务器状态更新
        /// </summary>
        private void OnServerStatusUpdated()
        {
            Log.Verbose($"服务器状态更新事件触发，批量更新模式: {m_batchUpdateMode}");

            // 在批量更新模式下，不立即更新UI
            if (!m_batchUpdateMode)
            {
                Log.Verbose("执行服务器列表更新");
                UpdateServersList();
            }
            else
            {
                Log.Verbose("批量更新模式中，跳过UI更新");
            }
        }

        #region 批量更新管理

        /// <summary>
        /// 启动批量更新模式
        /// </summary>
        private void StartBatchUpdateMode()
        {
            m_batchUpdateMode = true;
            m_localDiscoveryCompleted = false;
            m_batchUpdateStartTime = DateTime.Now;

            Log.Information($"启动批量更新模式，等待服务器检查完成（初始: {m_servers.Count} 个）");
        }

        /// <summary>
        /// 结束批量更新模式
        /// </summary>
        private void EndBatchUpdateMode()
        {
            m_batchUpdateMode = false;
            UpdateServersList();
            Log.Information("批量更新模式结束，服务器列表已显示");
        }

        /// <summary>
        /// 标记本地发现完成
        /// </summary>
        private void MarkLocalDiscoveryCompleted()
        {
            m_localDiscoveryCompleted = true;
            Log.Information("本地房间发现完成");
        }

        #endregion

        /// <summary>
        /// 检查批量更新是否完成
        /// </summary>
        private void CheckBatchUpdateCompletion()
        {
            // 统计完成的服务器数量
            int totalServers = m_servers.Count;
            int completedServers = m_servers.Count(s => s.State == ServerState.Online || s.State == ServerState.Offline);

            // 检查是否所有服务器都已完成检查，并且本地发现也已完成
            bool allServersCompleted = (totalServers > 0) && (completedServers >= totalServers);
            bool localDiscoveryDone = m_localDiscoveryCompleted;



            // 超时检查（1秒）
            bool isTimeout = (DateTime.Now - m_batchUpdateStartTime).TotalSeconds > 1;

            if ((allServersCompleted && localDiscoveryDone) || isTimeout)
            {
                if (isTimeout)
                {
                    Log.Warning($"批量更新超时，强制显示结果 (服务器: {completedServers}/{totalServers}, 本地发现: {localDiscoveryDone})");
                }
                else
                {
                    Log.Information($"批量更新完成，显示 {completedServers} 个服务器结果 (本地发现: {localDiscoveryDone})");
                }

                EndBatchUpdateMode();
            }
            else
            {
                // 记录当前进度（用于调试）
                Log.Verbose($"批量更新进度: 服务器 {completedServers}/{totalServers}, 本地发现: {localDiscoveryDone}");
            }
        }

        /// <summary>
        /// 启动本地房间发现
        /// </summary>
        private void StartLocalDiscovery()
        {
            if (m_isDiscoveringLocal)
            {
                return; // 已经在发现中，避免重复启动
            }

            m_isDiscoveringLocal = true;
            Log.Information("开始本地房间发现...");

            m_serverChecker.DiscoverLocalServers(m_servers, () =>
            {
                m_isDiscoveringLocal = false;
                MarkLocalDiscoveryCompleted();
            });
        }

        private void OnRefreshClicked()
        {
            // 检查是否在1秒限制内
            double elapsedSeconds = (DateTime.Now - m_lastManualRefreshTime).TotalSeconds;
            if (elapsedSeconds < MANUAL_REFRESH_INTERVAL_SECONDS)
            {
                Log.Information($"手动刷新被限制，距离上次刷新仅 {elapsedSeconds:F1}秒，需要等待 {MANUAL_REFRESH_INTERVAL_SECONDS - elapsedSeconds:F1}秒");
                return;
            }

            // 更新上次手动刷新时间
            m_lastManualRefreshTime = DateTime.Now;

            Log.Information("执行手动刷新服务器状态");

            // 清空当前列表，显示加载状态
            m_serverListManager.ClearServerList();
            // 刷新功能 - 只刷新服务器状态，不重新加载云端列表
            RefreshServerStatus();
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
                // 使用收藏管理器添加服务器
                if (FavoriteServerManager.AddToFavorites(m_servers, name, address))
                {
                    // 立即开始检查新服务器
                    var newServer = m_servers.FirstOrDefault(s => s.HasSameAddress(address));
                    if (newServer != null)
                    {
                        m_serverChecker.CheckSingleServerAsync(newServer);
                    }

                    // 更新UI显示
                    UpdateServersList();

                    DialogsManager.ShowDialog(null, new MessageDialog("提示", $"服务器 {address} 已添加到收藏", "确定", null, null));
                }
                else
                {
                    DialogsManager.ShowDialog(null, new MessageDialog("提示", $"服务器地址 {address} 已在收藏列表中", "确定", null, null));
                }
            }
            catch (Exception ex)
            {
                Log.Error($"添加服务器失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "添加服务器失败", "确定", null, null));
            }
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
            // 初始化服务器列表（包括加载云端列表）
            InitializeServerList();
        }

        /// <summary>
        /// 直接添加服务器到收藏（不需要确认对话框）
        /// </summary>
        private void AddToFavoritesDirect(SimpleServer server)
        {
            try
            {
                if (FavoriteServerManager.AddToFavorites(m_servers, server.Name, server.Address))
                {
                    Log.Information($"服务器 {server.Name} 已添加到收藏");

                    // 立即更新UI显示，确保收藏状态正确显示
                    UpdateServersList();

                    // 重新选中该服务器以保持用户的选择状态
                    var updatedServer = m_servers.FirstOrDefault(s => s.HasSameAddress(server.Address));
                    if (updatedServer != null)
                    {
                        m_serversListWidget.SelectedItem = updatedServer;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"添加收藏失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "添加收藏失败", "确定", null, null));
            }
        }

        /// <summary>
        /// 直接移除服务器收藏（不需要确认对话框）
        /// </summary>
        private void RemoveFavoriteServerDirect(SimpleServer server)
        {
            try
            {
                if (FavoriteServerManager.RemoveFromFavorites(m_servers, server))
                {
                    Log.Information($"服务器 {server.Name} 已移除收藏");

                    // 立即更新UI显示，确保收藏状态正确显示
                    UpdateServersList();

                    // 重新选中该服务器以保持用户的选择状态
                    var updatedServer = m_servers.FirstOrDefault(s => s.HasSameAddress(server.Address));
                    if (updatedServer != null)
                    {
                        m_serversListWidget.SelectedItem = updatedServer;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"移除收藏失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "移除收藏失败", "确定", null, null));
            }
        }

        public override void Leave()
        {
            // 离开屏幕时的清理工作
            m_serverChecker?.Dispose();
            base.Leave();
        }

        #region 定时自动更新

        /// <summary>
        /// 检查是否需要定时自动更新
        /// </summary>
        private void CheckAutoUpdate()
        {
            // 如果正在批量更新中，不进行自动更新
            if (m_batchUpdateMode)
            {
                return;
            }

            // 检查是否到了自动更新时间
            double elapsedSeconds = (DateTime.Now - m_lastAutoUpdateTime).TotalSeconds;
            if (elapsedSeconds >= AUTO_UPDATE_INTERVAL_SECONDS)
            {
                Log.Information($"定时自动刷新服务器状态 (距离上次更新: {elapsedSeconds:F1}秒)");

                // 重置定时器
                m_lastAutoUpdateTime = DateTime.Now;

                // 只刷新服务器状态，不重新加载云端列表
                RefreshServerStatus();
            }
        }

        #endregion
    }
}
