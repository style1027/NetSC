using System;
using System.Diagnostics;

namespace Game
{
    /// <summary>
    /// 维度进程状态枚举
    /// </summary>
    public enum DimensionProcessStatus
    {
        /// <summary>
        /// 未启动
        /// </summary>
        NotStarted,

        /// <summary>
        /// 正在启动
        /// </summary>
        Starting,

        /// <summary>
        /// 运行中
        /// </summary>
        Running,

        /// <summary>
        /// 正在停止
        /// </summary>
        Stopping,

        /// <summary>
        /// 已停止
        /// </summary>
        Stopped,

        /// <summary>
        /// 异常状态
        /// </summary>
        Error
    }

    /// <summary>
    /// 维度进程信息类
    /// </summary>
    public class DimensionProcessInfo
    {
        /// <summary>
        /// 维度索引
        /// </summary>
        public int WorldIndex { get; set; }

        /// <summary>
        /// 进程唯一标识符
        /// </summary>
        public string ProcessId { get; set; }

        /// <summary>
        /// 分配的端口号
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// IPC管道名称
        /// </summary>
        public string PipeName { get; set; }

        /// <summary>
        /// 进程状态
        /// </summary>
        public DimensionProcessStatus Status { get; set; } = DimensionProcessStatus.NotStarted;

        /// <summary>
        /// 系统进程对象
        /// </summary>
        public Process Process { get; set; }

        /// <summary>
        /// 关联的维度信息
        /// </summary>
        public DimensionInfo DimensionInfo { get; set; }

        /// <summary>
        /// 进程启动时间
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// 进程停止时间
        /// </summary>
        public DateTime? StopTime { get; set; }

        /// <summary>
        /// 最后一次心跳时间
        /// </summary>
        public DateTime LastHeartbeat { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// 重启次数
        /// </summary>
        public int RestartCount { get; set; }

        /// <summary>
        /// 最大重启次数
        /// </summary>
        public int MaxRestartCount { get; set; } = 3;

        /// <summary>
        /// 进程是否正在运行
        /// </summary>
        public bool IsRunning => Status == DimensionProcessStatus.Running && 
                                 Process != null && 
                                 !Process.HasExited;

        /// <summary>
        /// 进程是否需要重启
        /// </summary>
        public bool NeedsRestart => Status == DimensionProcessStatus.Error && 
                                    RestartCount < MaxRestartCount;

        /// <summary>
        /// 运行时长
        /// </summary>
        public TimeSpan RunningTime
        {
            get
            {
                if (Status == DimensionProcessStatus.Running)
                {
                    return DateTime.UtcNow - StartTime;
                }
                else if (StopTime.HasValue)
                {
                    return StopTime.Value - StartTime;
                }
                return TimeSpan.Zero;
            }
        }

        /// <summary>
        /// 更新心跳时间
        /// </summary>
        public void UpdateHeartbeat()
        {
            LastHeartbeat = DateTime.UtcNow;
        }

        /// <summary>
        /// 检查是否心跳超时
        /// </summary>
        /// <param name="timeoutSeconds">超时秒数</param>
        /// <returns>是否超时</returns>
        public bool IsHeartbeatTimeout(int timeoutSeconds = 30)
        {
            if (Status != DimensionProcessStatus.Running)
                return false;

            return (DateTime.UtcNow - LastHeartbeat).TotalSeconds > timeoutSeconds;
        }

        /// <summary>
        /// 设置错误状态
        /// </summary>
        /// <param name="errorMessage">错误信息</param>
        public void SetError(string errorMessage)
        {
            Status = DimensionProcessStatus.Error;
            ErrorMessage = errorMessage;
            StopTime = DateTime.UtcNow;
        }

        /// <summary>
        /// 重置重启计数
        /// </summary>
        public void ResetRestartCount()
        {
            RestartCount = 0;
            ErrorMessage = null;
        }

        /// <summary>
        /// 增加重启计数
        /// </summary>
        public void IncrementRestartCount()
        {
            RestartCount++;
        }

        /// <summary>
        /// 获取进程信息摘要
        /// </summary>
        /// <returns>进程信息字符串</returns>
        public override string ToString()
        {
            return $"World {WorldIndex}: {Status}, Port {Port}, PID {ProcessId}, Running {RunningTime:hh\\:mm\\:ss}";
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                Process?.Dispose();
            }
            catch
            {
                // 忽略释放异常
            }
            Process = null;
        }
    }
}
