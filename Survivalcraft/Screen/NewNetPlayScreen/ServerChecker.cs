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

namespace Game
{
    /// <summary>
    /// 服务器检查器 - 负责检查服务器状态和信息
    /// </summary>
    public class ServerChecker
    {
        // 检查任务管理
        private List<Thread> m_runningTasks = new List<Thread>();

        // 防止多线程同时更新的锁
        private readonly object m_updateLock = new object();

        // 服务器状态更新事件
        public event Action OnServerStatusUpdated;

        /// <summary>
        /// 开始检查服务器列表
        /// </summary>
        public void StartServerChecking(List<SimpleServer> servers)
        {
            // 停止所有正在运行的检查任务
            StopAllCheckTasks();

            // 逐个检查服务器，每个服务器间隔一定时间开始检查
            for (int i = 0; i < servers.Count; i++)
            {
                int index = i; // 捕获循环变量
                var server = servers[index];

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

        /// <summary>
        /// 检查单个服务器信息
        /// </summary>
        public void CheckServerInfo(SimpleServer server)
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
                                lock (m_updateLock)
                                {
                                    server.State = ServerState.Online;
                                    server.Ping = stopwatch.ElapsedMilliseconds;
                                    server.PlayerCount = serverInfoPackage.m_clientCount;
                                    server.MaxPlayerCount = serverInfoPackage.m_maxPlayerCount;
                                    server.GameMode = serverInfoPackage.m_gameMode;
                                    server.TimeOfDay = serverInfoPackage.m_timeOfDay;
                                    server.Season = serverInfoPackage.m_season;
                                    server.TimeOfSeason = serverInfoPackage.m_timeOfSeason;
                                    server.HasPassword = serverInfoPackage.m_needPasswd;
                                    server.IsNeedLoginCommunity = serverInfoPackage.m_needLogin;
                                    server.Version = serverInfoPackage.m_version;
                                }

                                received = true;

                                // 触发状态更新事件
                                OnServerStatusUpdated?.Invoke();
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
                    lock (m_updateLock)
                    {
                        server.State = ServerState.Offline;
                    }
                    // 触发状态更新事件
                    OnServerStatusUpdated?.Invoke();
                }
            }
            catch
            {
                lock (m_updateLock)
                {
                    server.State = ServerState.Offline;
                }
                // 触发状态更新事件
                OnServerStatusUpdated?.Invoke();
            }
            finally
            {
                net.Stop();
            }
        }

        /// <summary>
        /// 停止所有检查任务
        /// </summary>
        public void StopAllCheckTasks()
        {
            try
            {
                foreach (var task in m_runningTasks)
                {
                    if (task != null && task.IsAlive)
                    {
                        // 注意：Thread.Abort在.NET Core中不可用，这里只是标记
                        // 实际的网络操作会在超时后自动结束
                    }
                }
                m_runningTasks.Clear();
            }
            catch (Exception ex)
            {
                Log.Error($"停止检查任务失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查单个服务器（异步）
        /// </summary>
        public void CheckSingleServerAsync(SimpleServer server)
        {
            var checkThread = new Thread(() =>
            {
                CheckServerInfo(server);
            })
            {
                IsBackground = true
            };

            checkThread.Start();
            m_runningTasks.Add(checkThread);
        }

        /// <summary>
        /// 发现本地局域网服务器
        /// </summary>
        public void DiscoverLocalServers(List<SimpleServer> servers, Action onCompleted = null)
        {
            var discoveryThread = new Thread(() =>
            {
                var listener = new EventBasedNetListener();
                var net = new NetManager(listener) { ReuseAddress = true };
                bool received = false;

                try
                {
                    net.UnconnectedMessagesEnabled = true;
                    net.Start();
                    var stopwatch = Stopwatch.StartNew();

                    listener.NetworkReceiveUnconnectedEvent += (ep, reader, messageType) =>
                    {
                        if (ep.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                            return;

                        try
                        {
                            ServerInfoPackage serverInfoPackage = PackageManager.DecodePackage<ServerInfoPackage>(null, reader, null, null, ep);

                            // 检查是否已存在该服务器
                            string serverAddress = $"{ep.Address}:{ep.Port}";
                            var existingServer = servers.FirstOrDefault(s => s.HasSameAddress(serverAddress));

                            if (existingServer == null)
                            {
                                // 创建新的本地发现服务器
                                var localServer = new SimpleServer
                                {
                                    Name = $"本地房间 {ep.Address}",
                                    Address = serverAddress,
                                    State = ServerState.Online,
                                    IsLocalDiscovered = true,
                                    Ping = stopwatch.ElapsedMilliseconds,
                                    PlayerCount = serverInfoPackage.m_clientCount,
                                    MaxPlayerCount = serverInfoPackage.m_maxPlayerCount,
                                    GameMode = serverInfoPackage.m_gameMode,
                                    TimeOfDay = serverInfoPackage.m_timeOfDay,
                                    Season = serverInfoPackage.m_season,
                                    TimeOfSeason = serverInfoPackage.m_timeOfSeason,
                                    HasPassword = serverInfoPackage.m_needPasswd,
                                    IsNeedLoginCommunity = serverInfoPackage.m_needLogin,
                                    Version = serverInfoPackage.m_version
                                };

                                lock (m_updateLock)
                                {
                                    servers.Add(localServer);
                                }

                                Log.Information($"发现本地服务器: {serverAddress}");
                            }
                            else if (!existingServer.IsLocalDiscovered)
                            {
                                // 更新现有服务器为本地发现
                                lock (m_updateLock)
                                {
                                    existingServer.IsLocalDiscovered = true;
                                    existingServer.State = ServerState.Online;
                                    existingServer.Ping = stopwatch.ElapsedMilliseconds;
                                    existingServer.PlayerCount = serverInfoPackage.m_clientCount;
                                    existingServer.MaxPlayerCount = serverInfoPackage.m_maxPlayerCount;
                                    existingServer.GameMode = serverInfoPackage.m_gameMode;
                                    existingServer.TimeOfDay = serverInfoPackage.m_timeOfDay;
                                    existingServer.Season = serverInfoPackage.m_season;
                                    existingServer.TimeOfSeason = serverInfoPackage.m_timeOfSeason;
                                    existingServer.HasPassword = serverInfoPackage.m_needPasswd;
                                    existingServer.IsNeedLoginCommunity = serverInfoPackage.m_needLogin;
                                    existingServer.Version = serverInfoPackage.m_version;
                                }

                                Log.Information($"更新服务器为本地发现: {serverAddress}");
                            }

                            received = true;
                            // 触发状态更新事件
                            OnServerStatusUpdated?.Invoke();
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"处理本地服务器发现失败: {ex.Message}");
                        }
                    };

                    // 发送广播请求
                    NetNode.SendWriterFromPackage(net, new IPackage[] { new ServerInfoPackage(true) }, null);

                    // 等待2秒收集本地服务器响应
                    while (stopwatch.ElapsedMilliseconds < 2000)
                    {
                        net.PollEvents();
                        Thread.Sleep(1);
                    }

                    Log.Information($"本地服务器发现完成，耗时: {stopwatch.ElapsedMilliseconds}ms");
                }
                catch (Exception ex)
                {
                    Log.Error($"本地服务器发现失败: {ex.Message}");
                }
                finally
                {
                    net.Stop();
                    onCompleted?.Invoke();
                }
            })
            {
                IsBackground = true
            };

            discoveryThread.Start();
            m_runningTasks.Add(discoveryThread);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            StopAllCheckTasks();
        }
    }
}
