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
        private BevelledButtonWidget m_favoriteToggleButton;
        private BevelledButtonWidget m_refreshButton;

        // 服务器列表
        private List<SimpleServer> m_servers = new List<SimpleServer>();

        // 服务器检查器
        private ServerChecker m_serverChecker;

        // 窄屏模式检测
        private bool m_isNarrowScreen = false;

        // 防止多线程同时更新UI的锁
        private readonly object m_updateLock = new object();

        public NewNetPlayScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/NewNetPlayScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_serversListWidget = Children.Find<ListPanelWidget>("ServersList");
            m_createRoomButton = Children.Find<BevelledButtonWidget>("CreateRoom");
            m_addRoomButton = Children.Find<BevelledButtonWidget>("AddRoom");
            m_favoriteToggleButton = Children.Find<BevelledButtonWidget>("FavoriteToggle");
            m_refreshButton = Children.Find<BevelledButtonWidget>("Refresh");

            // 初始化服务器检查器
            m_serverChecker = new ServerChecker();
            m_serverChecker.OnServerStatusUpdated += UpdateServersList;

            // 设置列表项工厂
            m_serversListWidget.ItemWidgetFactory = CreateServerWidget;
            m_serversListWidget.ItemClicked = OnServerClicked;

            // 初始化服务器列表
            InitializeServersFromConfig();
        }

        private void InitializeServersFromConfig()
        {
            m_servers.Clear();

            // 停止所有正在运行的检查任务
            m_serverChecker.StopAllCheckTasks();

            // 首先加载收藏服务器
            var favoriteServers = FavoriteServerManager.LoadFavoriteServers();
            m_servers.AddRange(favoriteServers);

            // 从硬编码配置创建服务器列表
            var hardcodedServers = ServerConfigParser.GetHardcodedServers();
            foreach (var server in hardcodedServers)
            {
                // 检查是否已存在相同地址的服务器（避免重复）
                if (!m_servers.Any(s => s.HasSameAddress(server.Address)))
                {
                    m_servers.Add(server);
                }
            }

            UpdateServersList();

            // 开始逐个检查服务器
            m_serverChecker.StartServerChecking(m_servers);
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
                    // 双击处理：根据服务器类型执行不同操作
                    if (server.IsFavorite)
                    {
                        // 收藏服务器：显示管理菜单
                        ShowFavoriteServerMenu(server);
                    }
                    else
                    {
                        // 普通服务器：直接连接
                        ConnectToServer(server);
                    }
                }
                // 第一次点击只是选择项目，ListPanelWidget会自动设置SelectedItem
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
                            // 使用收藏管理器移除服务器
                            if (FavoriteServerManager.RemoveFromFavorites(m_servers, server))
                            {
                                // 更新UI显示
                                UpdateServersList();
                            }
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

                    // 保存当前选中的服务器
                    var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;

                    // 完全重建列表（避免增量更新的复杂性和潜在问题）
                    Log.Information($"重建服务器列表，显示 {displayServers.Count} 个服务器");

                    m_serversListWidget.ClearItems();
                    foreach (var server in displayServers)
                    {
                        m_serversListWidget.AddItem(server);
                    }

                    // 恢复选中状态
                    if (selectedServer != null)
                    {
                        var restoredServer = displayServers.FirstOrDefault(s => s.HasSameAddress(selectedServer.Address));
                        if (restoredServer != null)
                        {
                            m_serversListWidget.SelectedItem = restoredServer;
                        }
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

            if (m_favoriteToggleButton.IsClicked)
            {
                OnFavoriteToggleClicked();
            }

            if (m_refreshButton.IsClicked)
            {
                OnRefreshClicked();
            }

            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                OnExitClicked();
            }

            // 更新收藏按钮状态
            UpdateFavoriteButton();

            // 更新状态提示
            UpdateStatusHint();
        }

        private void UpdateFavoriteButton()
        {
            var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;

            if (selectedServer != null)
            {
                // 有选中的服务器，显示收藏按钮
                m_favoriteToggleButton.IsVisible = true;

                if (selectedServer.IsFavorite)
                {
                    // 已收藏，显示取消收藏按钮
                    m_favoriteToggleButton.Text = "取消收藏";
                    // 设置为红色调，表示移除操作
                    var rectangle = m_favoriteToggleButton.Children.Find<BevelledRectangleWidget>("BevelledButton.Rectangle", false);
                    if (rectangle != null)
                    {
                        rectangle.CenterColor = new Color(150, 50, 35);
                        rectangle.BevelColor = new Color(150, 50, 35);
                    }
                }
                else
                {
                    // 未收藏，显示收藏按钮
                    m_favoriteToggleButton.Text = "收藏";
                    // 设置为金色调，表示收藏操作
                    var rectangle = m_favoriteToggleButton.Children.Find<BevelledRectangleWidget>("BevelledButton.Rectangle", false);
                    if (rectangle != null)
                    {
                        rectangle.CenterColor = new Color(255, 215, 0);
                        rectangle.BevelColor = new Color(255, 215, 0);
                    }
                    else
                    {
                        // 如果没有找到Rectangle，创建一个
                        var newRectangle = new BevelledRectangleWidget
                        {
                            Name = "BevelledButton.Rectangle",
                            CenterColor = new Color(255, 215, 0),
                            BevelColor = new Color(255, 215, 0)
                        };
                        m_favoriteToggleButton.Children.Add(newRectangle);
                    }
                }
            }
            else
            {
                // 没有选中的服务器，隐藏收藏按钮
                m_favoriteToggleButton.IsVisible = false;
            }
        }

        private void UpdateStatusHint()
        {
            // 查找状态提示标签（如果存在）
            var statusHintLabel = Children.Find<LabelWidget>("StatusHint", false);
            if (statusHintLabel != null)
            {
                var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;
                if (selectedServer != null)
                {
                    if (selectedServer.IsFavorite)
                    {
                        statusHintLabel.Text = $"已选择收藏服务器: {selectedServer.Name} - 再次点击显示管理菜单";
                    }
                    else
                    {
                        if (selectedServer.State == ServerState.Online)
                        {
                            statusHintLabel.Text = $"已选择服务器: {selectedServer.Name} - 再次点击连接服务器";
                        }
                        else
                        {
                            statusHintLabel.Text = $"已选择服务器: {selectedServer.Name} - 服务器不在线，无法连接";
                        }
                    }
                }
                else
                {
                    statusHintLabel.Text = "点击选择服务器，再次点击执行操作";
                }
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

        private void OnFavoriteToggleClicked()
        {
            var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;
            if (selectedServer != null)
            {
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
        }

        private void OnRefreshClicked()
        {
            // 刷新功能 - 重新检查所有服务器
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
            // 进入屏幕时刷新服务器列表
            InitializeServersFromConfig();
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
                    // 更新UI显示
                    UpdateServersList();
                    Log.Information($"服务器 {server.Name} 已添加到收藏");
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
                    // 更新UI显示
                    UpdateServersList();
                    Log.Information($"服务器 {server.Name} 已移除收藏");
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
    }
}
