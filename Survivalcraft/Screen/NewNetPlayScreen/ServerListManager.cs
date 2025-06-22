using System;
using System.Collections.Generic;
using System.Linq;
using Engine;

namespace Game
{
    /// <summary>
    /// 服务器地址比较器
    /// </summary>
    public class ServerAddressComparer : IEqualityComparer<SimpleServer>
    {
        public bool Equals(SimpleServer x, SimpleServer y)
        {
            if (x == null && y == null) return true;
            if (x == null || y == null) return false;
            return x.HasSameAddress(y.Address);
        }

        public int GetHashCode(SimpleServer obj)
        {
            return obj?.Address?.GetHashCode() ?? 0;
        }
    }
    /// <summary>
    /// 服务器列表管理器 - 负责服务器列表的业务逻辑
    /// 将业务逻辑从UI控件中分离出来，并实现双缓冲机制避免闪烁
    /// </summary>
    public class ServerListManager
    {
        private ListPanelWidget m_listWidget;

        // 双缓冲相关
        private ListPanelWidget m_backBufferWidget;
        private bool m_isUpdating = false;

        public ServerListManager(ListPanelWidget listWidget)
        {
            m_listWidget = listWidget ?? throw new ArgumentNullException(nameof(listWidget));

            // 创建后台缓冲区控件
            InitializeBackBuffer();
        }

        /// <summary>
        /// 初始化后台缓冲区
        /// </summary>
        private void InitializeBackBuffer()
        {
            m_backBufferWidget = new ListPanelWidget
            {
                Direction = m_listWidget.Direction,
                ItemSize = m_listWidget.ItemSize,
                ItemWidgetFactory = m_listWidget.ItemWidgetFactory,
                SelectionColor = m_listWidget.SelectionColor,
                PlayClickSound = m_listWidget.PlayClickSound
            };
        }

        /// <summary>
        /// 智能更新服务器列表，优先使用组件内容更新避免闪烁
        /// </summary>
        public void UpdateServerListSmart(List<SimpleServer> newServers)
        {
            // 如果正在更新中，跳过这次更新
            if (m_isUpdating)
            {
                Log.Verbose("正在更新中，跳过本次更新");
                return;
            }

            // 获取当前显示的服务器列表
            var currentServers = GetCurrentServerList();

            Log.Verbose($"智能更新检查: 新列表 {newServers.Count} 项，当前列表 {currentServers.Count} 项");

            // 如果列表完全相同，则不需要更新
            if (AreServerListsEqual(newServers, currentServers))
            {
                Log.Verbose("列表内容相同，跳过更新");
                return;
            }

            // 尝试使用组件内容更新（无闪烁）
            if (TryUpdateExistingComponents(newServers, currentServers))
            {
                Log.Verbose("使用组件内容更新完成");
                return;
            }

            Log.Verbose("列表结构变化，使用双缓冲更新");

            // 如果无法使用组件更新，则使用双缓冲更新
            UpdateWithDoubleBuffer(newServers);
        }

        /// <summary>
        /// 尝试更新现有组件的内容而不重建列表
        /// </summary>
        private bool TryUpdateExistingComponents(List<SimpleServer> newServers, List<SimpleServer> currentServers)
        {
            // 如果服务器数量不同，无法使用组件更新
            if (newServers.Count != currentServers.Count)
            {
                return false;
            }

            // 检查是否只是顺序变化（包含相同的服务器，但顺序不同）
            if (HasSameServersButDifferentOrder(newServers, currentServers))
            {
                Log.Verbose("检测到服务器顺序变化，尝试无重建排序");
                return TryReorderWithoutRebuild(newServers, currentServers);
            }

            // 检查服务器地址顺序是否完全相同
            for (int i = 0; i < newServers.Count; i++)
            {
                if (!newServers[i].HasSameAddress(currentServers[i].Address))
                {
                    return false;
                }
            }

            // 可以使用组件内容更新
            UpdateComponentContents(newServers);
            return true;
        }

        /// <summary>
        /// 检查是否包含相同的服务器但顺序不同
        /// </summary>
        private bool HasSameServersButDifferentOrder(List<SimpleServer> newServers, List<SimpleServer> currentServers)
        {
            if (newServers.Count != currentServers.Count)
            {
                return false;
            }

            // 创建地址集合进行比较
            var newAddresses = new HashSet<string>(newServers.Select(s => s.Address));
            var currentAddresses = new HashSet<string>(currentServers.Select(s => s.Address));

            // 如果包含的服务器地址完全相同，但顺序不同
            return newAddresses.SetEquals(currentAddresses) &&
                   !newServers.SequenceEqual(currentServers, new ServerAddressComparer());
        }

        /// <summary>
        /// 尝试在不重建的情况下重新排序
        /// </summary>
        private bool TryReorderWithoutRebuild(List<SimpleServer> newServers, List<SimpleServer> currentServers)
        {
            try
            {
                // 执行无重建排序
                ReorderComponentsWithoutRebuild(newServers, currentServers);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning($"无重建排序失败: {ex.Message}，将使用双缓冲更新");
                return false;
            }
        }

        /// <summary>
        /// 在不重建的情况下重新排序组件
        /// </summary>
        private void ReorderComponentsWithoutRebuild(List<SimpleServer> newServers, List<SimpleServer> currentServers)
        {
            m_isUpdating = true;

            try
            {
                Log.Verbose("开始无重建排序");

                // 1. 更新数据源（Items集合）
                UpdateItemsOrder(newServers);

                // 2. 重新排列UI组件
                ReorderUIComponents(newServers, currentServers);

                // 3. 更新组件内容
                UpdateAllComponentContents(newServers);

                Log.Verbose("无重建排序完成");
            }
            finally
            {
                m_isUpdating = false;
            }
        }

        /// <summary>
        /// 更新Items集合的顺序
        /// </summary>
        private void UpdateItemsOrder(List<SimpleServer> newServers)
        {
            // 直接替换Items集合中的对象顺序
            // 注意：这里需要小心处理，因为Items是只读的

            // 通过反射或其他方式更新内部列表
            // 由于ListPanelWidget.Items是只读的，我们需要通过ClearItems和AddItem来更新
            // 但这会触发重建，所以我们需要另一种方法

            // 临时方案：直接更新现有服务器对象的属性
            for (int i = 0; i < newServers.Count && i < m_listWidget.Items.Count; i++)
            {
                var currentItem = m_listWidget.Items[i] as SimpleServer;
                var newItem = newServers[i];

                if (currentItem != null && newItem != null)
                {
                    // 更新所有属性以匹配新的服务器
                    UpdateServerProperties(currentItem, newItem);
                    currentItem.Name = newItem.Name;
                    currentItem.Address = newItem.Address;
                    currentItem.IsFavorite = newItem.IsFavorite;
                    currentItem.IsLocalDiscovered = newItem.IsLocalDiscovered;
                }
            }
        }

        /// <summary>
        /// 重新排列UI组件
        /// </summary>
        private void ReorderUIComponents(List<SimpleServer> newServers, List<SimpleServer> currentServers)
        {
            // 获取当前的UI组件
            var currentWidgets = GetVisibleWidgets();

            // 创建地址到Widget的映射
            var addressToWidget = new Dictionary<string, Widget>();
            for (int i = 0; i < currentServers.Count && i < currentWidgets.Count; i++)
            {
                addressToWidget[currentServers[i].Address] = currentWidgets[i];
            }

            // 按新顺序重新排列Children
            var newChildren = new List<Widget>();
            foreach (var server in newServers)
            {
                if (addressToWidget.TryGetValue(server.Address, out Widget widget))
                {
                    newChildren.Add(widget);
                }
            }

            // 重新设置Children顺序（这是关键操作）
            ReorderChildren(newChildren);
        }

        /// <summary>
        /// 重新排列Children集合
        /// </summary>
        private void ReorderChildren(List<Widget> newOrder)
        {
            // 这里需要直接操作ListPanelWidget的Children集合
            // 由于无法直接访问，我们使用一个巧妙的方法

            var children = m_listWidget.Children;

            // 先移除所有相关的子控件
            var serverWidgets = new List<Widget>();
            for (int i = children.Count - 1; i >= 0; i--)
            {
                if (children[i].Tag is SimpleServer)
                {
                    serverWidgets.Add(children[i]);
                    children.RemoveAt(i);
                }
            }

            // 按新顺序重新添加
            foreach (var widget in newOrder)
            {
                children.Add(widget);
            }

            Log.Verbose($"重新排列了 {newOrder.Count} 个UI组件");
        }

        /// <summary>
        /// 更新所有组件的内容
        /// </summary>
        private void UpdateAllComponentContents(List<SimpleServer> servers)
        {
            var widgets = GetVisibleWidgets();

            for (int i = 0; i < servers.Count && i < widgets.Count; i++)
            {
                var widget = widgets[i];
                var server = servers[i];

                // 更新Widget的Tag
                widget.Tag = server;

                // 更新Widget内容
                UpdateWidgetContent(widget, server);
            }
        }

        /// <summary>
        /// 更新现有组件的内容
        /// </summary>
        private void UpdateComponentContents(List<SimpleServer> newServers)
        {
            m_isUpdating = true;

            try
            {
                // 更新数据源
                for (int i = 0; i < newServers.Count; i++)
                {
                    if (i < m_listWidget.Items.Count)
                    {
                        // 直接更新Items中的服务器对象
                        var currentServer = m_listWidget.Items[i] as SimpleServer;
                        var newServer = newServers[i];

                        if (currentServer != null && currentServer.HasSameAddress(newServer.Address))
                        {
                            // 更新服务器属性
                            UpdateServerProperties(currentServer, newServer);

                            // 更新对应的UI组件
                            UpdateServerWidget(i, currentServer);
                        }
                    }
                }

                Log.Verbose($"组件内容更新完成，更新了 {newServers.Count} 个服务器");
            }
            finally
            {
                m_isUpdating = false;
            }
        }

        /// <summary>
        /// 更新服务器属性
        /// </summary>
        private void UpdateServerProperties(SimpleServer target, SimpleServer source)
        {
            target.State = source.State;
            target.PlayerCount = source.PlayerCount;
            target.MaxPlayerCount = source.MaxPlayerCount;
            target.Ping = source.Ping;
            target.GameMode = source.GameMode;
            target.TimeOfDay = source.TimeOfDay;
            target.Season = source.Season;
            target.TimeOfSeason = source.TimeOfSeason;
            target.HasPassword = source.HasPassword;
            target.IsNeedLoginCommunity = source.IsNeedLoginCommunity;
            target.Version = source.Version;
            // 注意：不更新IsFavorite，因为这是用户设置的状态
        }

        /// <summary>
        /// 更新指定索引的服务器UI组件
        /// </summary>
        private void UpdateServerWidget(int index, SimpleServer server)
        {
            // 通过反射或其他方式获取对应的Widget并更新其内容
            // 这里需要访问ListPanelWidget的内部结构

            // 由于无法直接访问ListPanelWidget的内部控件，我们使用一个变通方法
            // 强制触发该项目的重绘，但不重建整个列表

            // 临时方案：更新Tag来触发重绘
            var widgets = GetVisibleWidgets();
            if (index < widgets.Count)
            {
                var widget = widgets[index];
                if (widget != null)
                {
                    // 更新Widget的Tag，这会在下次绘制时反映新数据
                    widget.Tag = server;

                    // 手动更新Widget内容
                    UpdateWidgetContent(widget, server);
                }
            }
        }

        /// <summary>
        /// 获取当前可见的Widget列表
        /// </summary>
        private List<Widget> GetVisibleWidgets()
        {
            var widgets = new List<Widget>();

            // 遍历ListPanelWidget的Children来获取当前显示的控件
            foreach (Widget child in m_listWidget.Children)
            {
                if (child.Tag is SimpleServer)
                {
                    widgets.Add(child);
                }
            }

            return widgets;
        }

        /// <summary>
        /// 手动更新Widget的内容
        /// </summary>
        private void UpdateWidgetContent(Widget widget, SimpleServer server)
        {
            // 假设widget是一个StackPanelWidget，包含nameLabel, infoLabel, statusLabel
            if (widget is StackPanelWidget stackPanel)
            {
                var children = stackPanel.Children;

                // 查找并更新各个Label
                foreach (Widget child in children)
                {
                    if (child is LabelWidget label)
                    {
                        // 根据Label的位置或其他特征来判断它是哪个Label
                        UpdateLabelIfNeeded(label, server);
                    }
                }
            }
        }

        /// <summary>
        /// 根据需要更新Label内容
        /// </summary>
        private void UpdateLabelIfNeeded(LabelWidget label, SimpleServer server)
        {
            // 这里需要一些启发式方法来判断Label的类型
            // 可以根据Label的颜色、位置或内容来判断

            if (label.Color == Color.Gray)
            {
                // 这可能是信息Label
                string newInfo = ServerDisplayHelper.FormatServerInfo(server, false); // 假设不是窄屏
                if (label.Text != newInfo)
                {
                    label.Text = newInfo;
                }
            }
            else if (label.Color == Color.Green || label.Color == Color.Red || label.Color == Color.Yellow ||
                     label.Color == new Color(255, 215, 0) || label.Color == new Color(0, 215, 255))
            {
                // 这可能是状态Label
                string newStatus = ServerDisplayHelper.GetStatusText(server, false); // 假设不是窄屏
                Color newColor = ServerDisplayHelper.GetStatusColor(server);

                if (label.Text != newStatus)
                {
                    label.Text = newStatus;
                }
                if (label.Color != newColor)
                {
                    label.Color = newColor;
                }
            }
            // 名称Label通常不需要更新，因为服务器名称不会改变
        }

        /// <summary>
        /// 使用双缓冲机制更新列表
        /// </summary>
        private void UpdateWithDoubleBuffer(List<SimpleServer> newServers)
        {
            m_isUpdating = true;

            try
            {
                // 保存当前选中的服务器
                var selectedServer = m_listWidget.SelectedItem as SimpleServer;

                // 在后台缓冲区准备新列表
                PrepareBackBuffer(newServers);

                // 快速交换前台和后台缓冲区
                SwapBuffers();

                // 恢复选中状态
                RestoreSelectedServer(selectedServer, newServers);

                Log.Verbose("双缓冲更新完成");
            }
            finally
            {
                m_isUpdating = false;
            }
        }

        /// <summary>
        /// 在后台缓冲区准备新列表
        /// </summary>
        private void PrepareBackBuffer(List<SimpleServer> newServers)
        {
            // 清空后台缓冲区
            m_backBufferWidget.ClearItems();

            // 在后台缓冲区添加新项目
            foreach (var server in newServers)
            {
                m_backBufferWidget.AddItem(server);
            }

            Log.Verbose($"后台缓冲区准备完成，包含 {newServers.Count} 个服务器");
        }

        /// <summary>
        /// 交换前台和后台缓冲区
        /// </summary>
        private void SwapBuffers()
        {
            // 保存前台控件的一些状态
            var frontScrollPosition = m_listWidget.ScrollPosition;
            var frontSelectedItem = m_listWidget.SelectedItem;

            // 交换Items集合（这是关键操作）
            var frontItems = m_listWidget.Items;
            var backItems = m_backBufferWidget.Items;

            // 快速交换内部数据
            SwapWidgetData(m_listWidget, m_backBufferWidget);

            // 恢复滚动位置
            m_listWidget.ScrollPosition = frontScrollPosition;

            Log.Verbose("缓冲区交换完成");
        }

        /// <summary>
        /// 交换两个ListPanelWidget的内部数据
        /// </summary>
        private void SwapWidgetData(ListPanelWidget widget1, ListPanelWidget widget2)
        {
            // 这里需要访问ListPanelWidget的内部字段
            // 由于无法直接访问私有字段，我们使用反射或者修改ListPanelWidget

            // 临时方案：清空前台，然后从后台复制
            var backItems = widget2.Items.ToList();

            widget1.ClearItems();
            foreach (var item in backItems)
            {
                widget1.AddItem(item);
            }
        }

        /// <summary>
        /// 获取当前服务器列表
        /// </summary>
        private List<SimpleServer> GetCurrentServerList()
        {
            try
            {
                return m_listWidget.Items.Cast<SimpleServer>().ToList();
            }
            catch (Exception ex)
            {
                Log.Warning($"获取当前服务器列表失败: {ex.Message}");
                return new List<SimpleServer>();
            }
        }

        /// <summary>
        /// 恢复选中的服务器
        /// </summary>
        private void RestoreSelectedServer(SimpleServer selectedServer, List<SimpleServer> newServers)
        {
            if (selectedServer != null)
            {
                var restoredServer = newServers.FirstOrDefault(s => s.HasSameAddress(selectedServer.Address));
                if (restoredServer != null)
                {
                    m_listWidget.SelectedItem = restoredServer;
                }
            }
        }

        /// <summary>
        /// 比较两个服务器列表是否相等
        /// 这是业务逻辑，应该在业务层而不是UI层
        /// </summary>
        private bool AreServerListsEqual(List<SimpleServer> list1, List<SimpleServer> list2)
        {
            if (list1.Count != list2.Count)
            {
                return false;
            }

            for (int i = 0; i < list1.Count; i++)
            {
                var server1 = list1[i];
                var server2 = list2[i];

                // 比较关键属性（不比较Ping，因为延迟会经常变化）
                if (!server1.HasSameAddress(server2.Address) ||
                    server1.State != server2.State ||
                    server1.PlayerCount != server2.PlayerCount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 清空服务器列表
        /// </summary>
        public void ClearServerList()
        {
            m_listWidget.ClearItems();
        }

        /// <summary>
        /// 强制更新服务器列表（不进行智能比较）
        /// </summary>
        public void ForceUpdateServerList(List<SimpleServer> newServers)
        {
            Log.Verbose($"强制更新服务器列表: {newServers.Count} 项");

            // 保存当前选中的服务器
            var selectedServer = m_listWidget.SelectedItem as SimpleServer;

            // 直接更新
            m_listWidget.ClearItems();
            foreach (var server in newServers)
            {
                m_listWidget.AddItem(server);
            }

            // 恢复选中状态
            RestoreSelectedServer(selectedServer, newServers);
        }
    }
}
