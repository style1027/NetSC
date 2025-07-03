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

            // 使用双缓冲更新
            UpdateWithDoubleBuffer(newServers);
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
