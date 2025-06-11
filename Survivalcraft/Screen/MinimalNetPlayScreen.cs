using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Net;
using System.Xml.Linq;

namespace Game
{
    public class MinimalNetPlayScreen : Screen
    {
        // 简化的服务器信息类
        public class SimpleServer
        {
            public string Name { get; set; }
            public string Address { get; set; }
            public string Status { get; set; } = "未知";
            public string Version { get; set; } = "2.2.0.0";
            public ushort PlayerCount { get; set; } = 0;
            public ushort MaxPlayerCount { get; set; } = 20;
            public GameMode GameMode { get; set; } = GameMode.Survival;
            public float TimeOfDay { get; set; } = 0.5f;
            public Season Season { get; set; } = Season.Summer;
            public float TimeOfSeason { get; set; } = 0.5f;
            public bool IsNeedLoginCommunity { get; set; } = false;
            public long Ping { get; set; } = 0;

            public override string ToString()
            {
                return Name; // 只显示名称，不显示IP地址
            }
        }

        // UI组件
        private ListPanelWidget m_serversListWidget;
        private BevelledButtonWidget m_connectButton;
        private BevelledButtonWidget m_refreshButton;
        private BevelledButtonWidget m_backButton;

        // 服务器列表
        private List<SimpleServer> m_servers = new List<SimpleServer>();

        public MinimalNetPlayScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/MinimalNetPlayScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_serversListWidget = Children.Find<ListPanelWidget>("ServersList");
            m_connectButton = Children.Find<BevelledButtonWidget>("Connect");
            m_refreshButton = Children.Find<BevelledButtonWidget>("Refresh");
            m_backButton = Children.Find<BevelledButtonWidget>("Back");

            // 设置列表项工厂
            m_serversListWidget.ItemWidgetFactory = CreateServerWidget;
            m_serversListWidget.ItemClicked = OnServerClicked;

            // 初始化一些示例服务器
            InitializeSampleServers();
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

        private void InitializeSampleServers()
        {
            m_servers.Clear();

            // 创建示例服务器，包含丰富的信息
            m_servers.Add(new SimpleServer
            {
                Name = "本地服务器",
                Address = "127.0.0.1:22222",
                Status = "在线",
                Version = "2.2.0.0",
                PlayerCount = 3,
                MaxPlayerCount = 20,
                GameMode = GameMode.Survival,
                TimeOfDay = 0.5f, // 中午
                Season = Season.Summer,
                TimeOfSeason = 0.6f,
                IsNeedLoginCommunity = false,
                Ping = 15
            });

            m_servers.Add(new SimpleServer
            {
                Name = "测试服务器",
                Address = "192.168.1.100:22222",
                Status = "在线",
                Version = "2.2.0.0",
                PlayerCount = 8,
                MaxPlayerCount = 30,
                GameMode = GameMode.Creative,
                TimeOfDay = 0.75f, // 黄昏
                Season = Season.Autumn,
                TimeOfSeason = 0.3f,
                IsNeedLoginCommunity = false,
                Ping = 45
            });

            m_servers.Add(new SimpleServer
            {
                Name = "社区服务器",
                Address = "community.example.com:22222",
                Status = "在线",
                Version = "2.2.0.0",
                PlayerCount = 15,
                MaxPlayerCount = 50,
                GameMode = GameMode.Challenging,
                TimeOfDay = 0.25f, // 黎明
                Season = Season.Winter,
                TimeOfSeason = 0.8f,
                IsNeedLoginCommunity = true,
                Ping = 120
            });

            m_servers.Add(new SimpleServer
            {
                Name = "冒险服务器",
                Address = "adventure.server.com:22222",
                Status = "在线",
                Version = "2.2.0.0",
                PlayerCount = 5,
                MaxPlayerCount = 15,
                GameMode = GameMode.Adventure,
                TimeOfDay = 0.0f, // 午夜
                Season = Season.Spring,
                TimeOfSeason = 0.2f,
                IsNeedLoginCommunity = false,
                Ping = 80
            });

            // 添加一个检查中状态的服务器
            m_servers.Add(new SimpleServer
            {
                Name = "检查中的服务器",
                Address = "checking.server.com:22222",
                Status = "检查中",
                Version = "2.2.0.0",
                PlayerCount = 0,
                MaxPlayerCount = 20,
                GameMode = GameMode.Survival,
                TimeOfDay = 0.5f,
                Season = Season.Summer,
                TimeOfSeason = 0.5f,
                IsNeedLoginCommunity = false,
                Ping = 0
            });

            // 添加一个不可用状态的服务器
            m_servers.Add(new SimpleServer
            {
                Name = "不可用服务器",
                Address = "offline.server.com:22222",
                Status = "不可用",
                Version = "2.2.0.0",
                PlayerCount = 0,
                MaxPlayerCount = 20,
                GameMode = GameMode.Survival,
                TimeOfDay = 0.5f,
                Season = Season.Summer,
                TimeOfSeason = 0.5f,
                IsNeedLoginCommunity = false,
                Ping = 0
            });

            // 添加一个名称很长的服务器来测试截断功能
            m_servers.Add(new SimpleServer
            {
                Name = "这是一个非常长的服务器名称用来测试截断功能",
                Address = "very-long-name-server.com:22222",
                Status = "在线",
                Version = "2.2.0.0",
                PlayerCount = 12,
                MaxPlayerCount = 25,
                GameMode = GameMode.Harmless,
                TimeOfDay = 0.6f,
                Season = Season.Autumn,
                TimeOfSeason = 0.7f,
                IsNeedLoginCommunity = false,
                Ping = 65
            });

            UpdateServersList();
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

            // 截断服务器名称如果太长
            string displayName = server.Name;
            if (displayName.Length > 9) // 限制名称长度
            {
                displayName = displayName.Substring(0, 8) + "...";
            }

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
            if (server.Status == "在线")
            {
                string timeOfDay = SubsystemTimeOfDay.GetTimeOfDayText(server.TimeOfDay);
                string seasonText = GetSeasonText(server.Season, server.TimeOfSeason);

                // 格式化玩家数量，不足10人前面补0 (例如: "03/20", "12/30")
                string playerInfo = $"{server.PlayerCount:D2}/{server.MaxPlayerCount:D2}";

                serverInfo = $"玩家 {playerInfo} | 模式: {LanguageControl.Get("GameMode", server.GameMode.ToString())} | {timeOfDay} | 季节: {seasonText} | 延迟: {server.Ping}ms";
            }
            else if (server.Status == "检查中")
            {
                serverInfo = "检查连接中...";
            }
            else
            {
                serverInfo = "连接失败";
            }

            var infoLabel = new LabelWidget
            {
                Text = serverInfo,
                Color = Color.Gray, // 保持灰色
                HorizontalAlignment = WidgetAlignment.Near, // 改为左对齐以保持对齐
                VerticalAlignment = WidgetAlignment.Center,
                Margin = new Vector2(5, 0)
            };

            var statusLabel = new LabelWidget
            {
                Text = server.Status,
                Color = server.Status == "在线" ? Color.Green : Color.Red,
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
            // 服务器被点击时的处理
            var server = (SimpleServer)item;
        }

        private void UpdateServersList()
        {
            m_serversListWidget.ClearItems();
            foreach (var server in m_servers)
            {
                m_serversListWidget.AddItem(server);
            }
        }

        public override void Update()
        {
            base.Update();

            // 处理按钮点击
            if (m_connectButton.IsClicked)
            {
                OnConnectClicked();
            }

            if (m_refreshButton.IsClicked)
            {
                OnRefreshClicked();
            }

            if (m_backButton.IsClicked)
            {
                OnBackClicked();
            }
        }

        private void OnConnectClicked()
        {
            var selectedServer = m_serversListWidget.SelectedItem as SimpleServer;
            if (selectedServer != null)
            {
                ConnectToServer(selectedServer);
            }
            else
            {
                DialogsManager.ShowDialog(null, new MessageDialog("提示", "请先选择一个服务器", "确定", null, null));
            }
        }

        private void OnRefreshClicked()
        {
            // 刷新服务器列表
            Log.Information("刷新服务器列表");
            
            // 这里可以添加实际的服务器发现逻辑
            // 现在只是简单地重新初始化示例服务器
            InitializeSampleServers();
        }

        private void OnBackClicked()
        {
            // 返回主菜单
            ScreensManager.SwitchScreen("MainMenu");
        }

        private void ConnectToServer(SimpleServer server)
        {
            try
            {
                Log.Information($"尝试连接到服务器: {server.Name} ({server.Address})");
                
                // 解析服务器地址
                if (CommonLib.Resolve(server.Address, out IPEndPoint endpoint))
                {
                    DialogsManager.HideAllDialogs();
                    ScreensManager.SwitchScreen("GameLoading", null, null, endpoint, null);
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
            InitializeSampleServers();
        }

        public override void Leave()
        {
            // 离开屏幕时的清理工作
            base.Leave();
        }
    }
}
