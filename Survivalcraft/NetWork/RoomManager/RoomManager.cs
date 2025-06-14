using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Engine;
using Game;

namespace Game.NetWork
{
    /// <summary>
    /// 房间管理器
    /// </summary>
    public static class RoomManager
    {
        private static RoomInfo _currentRoom = null;
        private static readonly List<RoomInfo> _discoveredRooms = new List<RoomInfo>();
        private static readonly object _lockObject = new object();

#if DESKTOP
        private static WindowsFrpManager _frpManager = null;
#endif

        /// <summary>
        /// 当前房间信息
        /// </summary>
        public static RoomInfo CurrentRoom => _currentRoom;

        /// <summary>
        /// 发现的房间列表
        /// </summary>
        public static List<RoomInfo> DiscoveredRooms
        {
            get
            {
                lock (_lockObject)
                {
                    return _discoveredRooms.ToList();
                }
            }
        }

        /// <summary>
        /// 房间列表更新事件
        /// </summary>
        public static event Action<List<RoomInfo>> OnRoomListUpdated;

        /// <summary>
        /// 房间状态变化事件
        /// </summary>
        public static event Action<RoomInfo> OnRoomStatusChanged;

        /// <summary>
        /// 创建房间
        /// </summary>
        public static async Task<RoomCreationResult> CreateRoom(RoomCreationSettings settings)
        {
            try
            {
                Log.Information($"开始创建房间: {settings.RoomName}");

                // 创建房间信息
                var room = new RoomInfo
                {
                    RoomName = settings.RoomName,
                    Password = settings.Password,
                    MaxPlayers = settings.MaxPlayers,
                    IsPublic = settings.IsPublic,
                    RelayServer = settings.RelayServer,
                    HostName = SettingsManager.CommunityAccessUser,
                    WorldSettings = settings.WorldSettings
                };

                // 启动服务器
                if (!CommonLib.StartServer())
                {
                    return new RoomCreationResult
                    {
                        Success = false,
                        ErrorMessage = "服务器启动失败：端口被占用"
                    };
                }

                // 设置本地地址
                room.LocalEndPoint = new System.Net.IPEndPoint(
                    System.Net.IPAddress.Parse(CommonLib.GetInnerIp()), 
                    SettingsManager.ServerPort
                );

                // 如果是公开房间，尝试FRP穿透
                if (settings.IsPublic)
                {
                    room.MappingStatus = PortMappingStatus.Testing;
                    Log.Information("开始FRP穿透");

                    var frpResult = await TryFrpConnection(settings, room);

                    if (frpResult.Success)
                    {
                        room.PublicEndPoint = new System.Net.IPEndPoint(
                            System.Net.IPAddress.Parse(frpResult.PublicAddress),
                            frpResult.PublicPort
                        );
                        room.MappingStatus = PortMappingStatus.Success;
                        room.ConnectionMethod = ConnectionMethod.FRP;
                        Log.Information($"FRP穿透成功: {room.PublicEndPoint}");
                    }
                    else
                    {
                        room.MappingStatus = PortMappingStatus.Failed;
                        room.ConnectionMethod = ConnectionMethod.Direct;
                        Log.Warning($"FRP穿透失败: {frpResult.Error?.Message}");
                        return new RoomCreationResult
                        {
                            Success = false,
                            ErrorMessage = frpResult.Error?.Message
                        };
                    }
                }

                room.Status = RoomStatus.Running;
                _currentRoom = room;

                // 如果是公开房间且有公网地址，注册到中心服务器
                if (settings.IsPublic && room.MappingStatus == PortMappingStatus.Success)
                {
                    await RegisterRoomToServer(room);
                }

                Log.Information($"房间创建成功: {room.RoomName}");
                OnRoomStatusChanged?.Invoke(room);

                return new RoomCreationResult
                {
                    Success = true,
                    Room = room,
                    ManualConfigGuide = room.MappingStatus == PortMappingStatus.Failed ? 
                        GetManualConfigGuide(room) : null
                };
            }
            catch (Exception ex)
            {
                Log.Error($"创建房间失败: {ex.Message}");
                return new RoomCreationResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        /// <summary>
        /// 尝试FRP连接
        /// </summary>
        private static async Task<FrpConnectionResult> TryFrpConnection(RoomCreationSettings settings, RoomInfo room)
        {
#if DESKTOP
            try
            {
                // 检查FRP安全环境
                if (!FrpSecurityHelper.PrepareSecurityEnvironment())
                {
                    return FrpConnectionResult.CreateFailure(
                        new FrpError(FrpErrorType.ProcessBlocked, "FRP环境检查失败")
                    );
                }

                // 选择FRP节点
                var selectedNode = settings.PreferredFrpNode ?? FrpNodes.GetBestNode();
                if (selectedNode == null)
                {
                    return FrpConnectionResult.CreateFailure(
                        new FrpError(FrpErrorType.NetworkError, "没有可用的FRP节点")
                    );
                }

                // 创建FRP管理器
                _frpManager = new WindowsFrpManager();
                _frpManager.OnStatusChanged += (status, message) => {
                    Log.Information($"FRP状态变化: {status} - {message}");
                };

                // 创建FRP隧道
                var result = await _frpManager.CreateTunnel(SettingsManager.ServerPort, selectedNode, room.RoomId);
                return result;
            }
            catch (Exception ex)
            {
                Log.Error($"FRP连接失败: {ex.Message}");
                return FrpConnectionResult.CreateFailure(
                    new FrpError(FrpErrorType.Unknown, ex.Message, ex)
                );
            }
#else
            return FrpConnectionResult.CreateFailure(
                new FrpError(FrpErrorType.NotSupported, "当前平台不支持FRP")
            );
#endif
        }

        /// <summary>
        /// 关闭当前房间
        /// </summary>
        public static async Task CloseCurrentRoom()
        {
            if (_currentRoom == null)
                return;

            try
            {
                Log.Information($"关闭房间: {_currentRoom.RoomName}");

                // 从中心服务器注销房间
                if (_currentRoom.IsPublic)
                {
                    await UnregisterRoomFromServer(_currentRoom);
                }

                // 停止FRP隧道
                CleanupFrpManager();

                // 停止服务器
                CommonLib.Net.StopImmediate();

                _currentRoom.Status = RoomStatus.Closed;
                OnRoomStatusChanged?.Invoke(_currentRoom);
                _currentRoom = null;

                Log.Information("房间已关闭");
            }
            catch (Exception ex)
            {
                Log.Error($"关闭房间失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 清理FRP管理器（确保进程被正确终止）
        /// </summary>
        public static void CleanupFrpManager()
        {
#if DESKTOP
            try
            {
                if (_frpManager != null)
                {
                    Log.Information("正在清理FRP管理器...");
                    _frpManager.StopTunnel();
                    _frpManager.Dispose();
                    _frpManager = null;
                    Log.Information("FRP管理器已清理");
                }

                // 额外的安全措施：清理所有可能的FRPC进程
                WindowsFrpManager.KillAllFrpcProcesses();
            }
            catch (Exception ex)
            {
                Log.Error($"清理FRP管理器失败: {ex.Message}");
            }
#endif
        }

        /// <summary>
        /// 更新房间信息
        /// </summary>
        public static void UpdateRoomInfo()
        {
            if (_currentRoom == null)
                return;

            try
            {
                // 更新当前人数
                _currentRoom.CurrentPlayers = CommonLib.Net.Clients.Count;
                
                // 更新心跳
                _currentRoom.UpdateHeartbeat();

                // 更新状态
                if (_currentRoom.CurrentPlayers >= _currentRoom.MaxPlayers)
                {
                    _currentRoom.Status = RoomStatus.Full;
                }
                else
                {
                    _currentRoom.Status = RoomStatus.Running;
                }

                OnRoomStatusChanged?.Invoke(_currentRoom);
            }
            catch (Exception ex)
            {
                Log.Error($"更新房间信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 连接到房间
        /// </summary>
        public static async Task<bool> ConnectToRoom(RoomInfo room, string password = null)
        {
            try
            {
                Log.Information($"连接到房间: {room.RoomName}");

                var endPoint = room.GetConnectionEndPoint();
                if (endPoint == null)
                {
                    Log.Error("无法获取房间连接地址");
                    return false;
                }

                // 使用现有的连接逻辑
                CommonLib.Net.ConnectServer(endPoint, password ?? "");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"连接房间失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取手动配置指导
        /// </summary>
        private static string GetManualConfigGuide(RoomInfo room)
        {
            return "无法建立公网连接，房间仅限局域网访问。\n\n" +
                   "如需公网访问，请：\n" +
                   "1. 检查网络连接\n" +
                   "2. 确保FRP工具正常运行\n" +
                   "3. 尝试选择其他FRP节点\n" +
                   "4. 检查杀毒软件是否阻止frpc.exe";
        }

        /// <summary>
        /// 注册房间到中心服务器
        /// </summary>
        private static async Task RegisterRoomToServer(RoomInfo room)
        {
            try
            {
                // TODO: 实现房间注册逻辑
                Log.Information($"注册房间到中心服务器: {room.RoomName}");
            }
            catch (Exception ex)
            {
                Log.Error($"注册房间失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从中心服务器注销房间
        /// </summary>
        private static async Task UnregisterRoomFromServer(RoomInfo room)
        {
            try
            {
                // TODO: 实现房间注销逻辑
                Log.Information($"从中心服务器注销房间: {room.RoomName}");
            }
            catch (Exception ex)
            {
                Log.Error($"注销房间失败: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 房间创建设置
    /// </summary>
    public class RoomCreationSettings
    {
        public string RoomName { get; set; }
        public string Password { get; set; }
        public int MaxPlayers { get; set; } = 8;
        public bool IsPublic { get; set; } = true;
        public string RelayServer { get; set; } = "自动选择";
        public string WorldSettings { get; set; }
        public FrpNode PreferredFrpNode { get; set; }
    }

    /// <summary>
    /// 房间创建结果
    /// </summary>
    public class RoomCreationResult
    {
        public bool Success { get; set; }
        public RoomInfo Room { get; set; }
        public string ErrorMessage { get; set; }
        public string ManualConfigGuide { get; set; }
    }
}
