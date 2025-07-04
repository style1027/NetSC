using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Engine;

namespace Game
{
    public class SearchAndAddDialog : Dialog
    {
        // UI组件
        private TextBoxWidget m_searchTextBox;
        private ListPanelWidget m_searchResultsList;
        private TextBoxWidget m_addServerTextBox;
        private ButtonWidget m_searchButton;
        private ButtonWidget m_addButton;
        private ButtonWidget m_connectButton;
        private ButtonWidget m_cancelButton;
        
        // 数据
        private List<SimpleServer> m_allServers;
        private List<SimpleServer> m_filteredServers;
        private Action<string> m_onAddServer;
        private Action<SimpleServer> m_onConnectServer;

        public SearchAndAddDialog(List<SimpleServer> allServers, Action<string> onAddServer, Action<SimpleServer> onConnectServer)
        {
            m_allServers = allServers ?? new List<SimpleServer>();
            m_filteredServers = new List<SimpleServer>();
            m_onAddServer = onAddServer;
            m_onConnectServer = onConnectServer;
            
            XElement node = ContentManager.Get<XElement>("Dialogs/SearchAndAddDialog");
            LoadContents(this, node);
            
            // 获取UI组件引用
            m_searchTextBox = Children.Find<TextBoxWidget>("SearchAndAdd.SearchTextBox");
            m_searchResultsList = Children.Find<ListPanelWidget>("SearchAndAdd.ResultsList");
            m_addServerTextBox = Children.Find<TextBoxWidget>("SearchAndAdd.AddServerTextBox");
            m_searchButton = Children.Find<ButtonWidget>("SearchAndAdd.SearchButton");
            m_addButton = Children.Find<ButtonWidget>("SearchAndAdd.AddButton");
            m_connectButton = Children.Find<ButtonWidget>("SearchAndAdd.ConnectButton");
            m_cancelButton = Children.Find<ButtonWidget>("SearchAndAdd.CancelButton");

            // 设置事件处理
            m_searchResultsList.ItemWidgetFactory = CreateServerWidget;
            m_searchResultsList.ItemClicked += OnServerClicked;
            
            // 初始化显示所有服务器
            ShowAllServers();

            // 设置焦点
            m_searchTextBox.HasFocus = true;
        }

        private void ShowAllServers()
        {
            // 显示所有服务器
            m_filteredServers = new List<SimpleServer>(m_allServers);

            // 更新列表显示
            m_searchResultsList.ClearItems();
            foreach (var server in m_filteredServers)
            {
                m_searchResultsList.AddItem(server);
            }
        }

        private void UpdateSearchResults()
        {
            string searchText = m_searchTextBox.Text?.Trim().ToLower() ?? "";
            
            if (string.IsNullOrEmpty(searchText))
            {
                // 显示所有服务器
                m_filteredServers = new List<SimpleServer>(m_allServers);
            }
            else
            {
                // 根据搜索文本过滤服务器
                m_filteredServers = m_allServers.Where(server =>
                    server.Name.ToLower().Contains(searchText) ||
                    server.Address.ToLower().Contains(searchText)
                ).ToList();
            }
            
            // 更新列表显示
            m_searchResultsList.ClearItems();
            foreach (var server in m_filteredServers)
            {
                m_searchResultsList.AddItem(server);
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
                Margin = new Vector2(5, 0)
            };

            // 智能截断服务器名称（和主联机页面一样的逻辑）
            string displayName = ServerDisplayHelper.TruncateServerName(server.Name);

            // 服务器名称
            var nameLabel = new LabelWidget
            {
                Text = displayName,
                Color = Color.White,
                VerticalAlignment = WidgetAlignment.Center,
                HorizontalAlignment = WidgetAlignment.Near,
                Size = new Vector2(300, 30), // 设置明确的高度
                Margin = new Vector2(5, 0)
            };

            // 状态标签
            var statusLabel = new LabelWidget
            {
                Text = GetServerStatusText(server),
                Color = GetServerStatusColor(server),
                VerticalAlignment = WidgetAlignment.Center,
                HorizontalAlignment = WidgetAlignment.Far,
                Size = new Vector2(50, 0), // 设置明确的高度
                Margin = new Vector2(5, 0)
            };

            stackPanel.Children.Add(nameLabel);
            stackPanel.Children.Add(new CanvasWidget { Size = new Vector2(float.PositiveInfinity, 0) });
            stackPanel.Children.Add(statusLabel);

            return stackPanel;
        }

        private string GetServerStatusText(SimpleServer server)
        {
            switch (server.State)
            {
                case ServerState.Online:
                    return "在线";
                case ServerState.Offline:
                    return "离线";
                case ServerState.Checking:
                    return "检查中...";
                default:
                    return "未知";
            }
        }

        private Color GetServerStatusColor(SimpleServer server)
        {
            switch (server.State)
            {
                case ServerState.Online:
                    return Color.Green;
                case ServerState.Offline:
                    return Color.Red;
                case ServerState.Checking:
                    return Color.Yellow;
                default:
                    return Color.Gray;
            }
        }

        private void OnServerClicked(object item)
        {
            var server = (SimpleServer)item;
            if (server != null)
            {
                // 更新连接按钮状态
                m_connectButton.IsEnabled = server.State == ServerState.Online;
            }
            else
            {
                m_connectButton.IsEnabled = false;
            }
        }

        public override void Update()
        {
            if (m_cancelButton.IsClicked || Input.Cancel)
            {
                DialogsManager.HideDialog(this);
            }
            else if (m_searchButton.IsClicked)
            {
                OnSearchButtonClicked();
            }
            else if (m_addButton.IsClicked)
            {
                OnAddButtonClicked();
            }
            else if (m_connectButton.IsClicked)
            {
                OnConnectButtonClicked();
            }
        }

        private void OnSearchButtonClicked()
        {
            UpdateSearchResults();
        }

        private void OnAddButtonClicked()
        {
            string address = m_addServerTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(address))
            {
                DialogsManager.ShowDialog(null, new MessageDialog("错误", "请输入服务器地址", "确定", null, null));
                return;
            }

            // 自动补全端口号
            if (!address.Contains(":"))
            {
                address = address + ":28887";
            }

            DialogsManager.HideDialog(this);
            m_onAddServer?.Invoke(address);
        }

        private void OnConnectButtonClicked()
        {
            var selectedServer = m_searchResultsList.SelectedItem as SimpleServer;
            if (selectedServer != null && selectedServer.State == ServerState.Online)
            {
                DialogsManager.HideDialog(this);
                m_onConnectServer?.Invoke(selectedServer);
            }
        }
    }
}
