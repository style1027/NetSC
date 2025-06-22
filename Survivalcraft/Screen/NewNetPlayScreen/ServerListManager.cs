using System;
using System.Collections.Generic;
using System.Linq;
using Engine;

namespace Game
{
    /// <summary>
    /// 服务器列表管理器 - 负责服务器列表的业务逻辑
    /// 将业务逻辑从UI控件中分离出来
    /// </summary>
    public class ServerListManager
    {
        private ListPanelWidget m_listWidget;

        public ServerListManager(ListPanelWidget listWidget)
        {
            m_listWidget = listWidget ?? throw new ArgumentNullException(nameof(listWidget));
        }

        /// <summary>
        /// 智能更新服务器列表，避免不必要的重建
        /// </summary>
        public void UpdateServerListSmart(List<SimpleServer> newServers)
        {
            // 获取当前显示的服务器列表
            var currentServers = GetCurrentServerList();

            Log.Verbose($"智能更新检查: 新列表 {newServers.Count} 项，当前列表 {currentServers.Count} 项");

            // 如果列表完全相同，则不需要更新
            if (AreServerListsEqual(newServers, currentServers))
            {
                Log.Verbose("列表内容相同，跳过更新");
                return;
            }

            Log.Verbose("列表内容有变化，执行批量更新");
            
            // 保存当前选中的服务器
            var selectedServer = m_listWidget.SelectedItem as SimpleServer;

            // 使用批量更新方法，减少重绘次数
            m_listWidget.UpdateItemsBatch(newServers);

            // 恢复选中状态
            RestoreSelectedServer(selectedServer, newServers);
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
            m_listWidget.UpdateItemsBatch(newServers);

            // 恢复选中状态
            RestoreSelectedServer(selectedServer, newServers);
        }
    }
}
