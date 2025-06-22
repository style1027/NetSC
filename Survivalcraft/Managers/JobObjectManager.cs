using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Engine;

namespace Game
{
    /// <summary>
    /// 作业对象管理器 - 确保父进程退出时子进程自动被系统销毁
    /// </summary>
    public static class JobObjectManager
    {
        #region Windows API 声明

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

        [DllImport("kernel32.dll")]
        private static extern bool SetInformationJobObject(IntPtr hJob, JobObjectInfoType infoType, IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength);

        [DllImport("kernel32.dll")]
        private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        private enum JobObjectInfoType
        {
            AssociateCompletionPortInformation = 7,
            BasicLimitInformation = 2,
            BasicUIRestrictions = 4,
            EndOfJobTimeInformation = 6,
            ExtendedLimitInformation = 9,
            SecurityLimitInformation = 5,
            GroupInformation = 11
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

        #endregion

        private static IntPtr _jobObject = IntPtr.Zero;
        private static bool _isInitialized = false;

        /// <summary>
        /// 初始化作业对象（父进程调用）
        /// </summary>
        /// <returns>是否初始化成功</returns>
        public static bool Initialize()
        {
            try
            {
                if (_isInitialized)
                    return true;

                // 创建作业对象
                _jobObject = CreateJobObject(IntPtr.Zero, null);
                if (_jobObject == IntPtr.Zero)
                {
                    Log.Error("创建作业对象失败");
                    return false;
                }

                // 设置作业对象属性：当作业对象关闭时杀死所有关联的进程
                var extendedInfo = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                extendedInfo.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;

                int length = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
                IntPtr extendedInfoPtr = Marshal.AllocHGlobal(length);
                try
                {
                    Marshal.StructureToPtr(extendedInfo, extendedInfoPtr, false);

                    bool success = SetInformationJobObject(_jobObject, JobObjectInfoType.ExtendedLimitInformation, extendedInfoPtr, (uint)length);
                    if (!success)
                    {
                        Log.Error("设置作业对象信息失败");
                        CloseHandle(_jobObject);
                        _jobObject = IntPtr.Zero;
                        return false;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(extendedInfoPtr);
                }

                // 将当前进程（父进程）添加到作业对象
                IntPtr currentProcess = GetCurrentProcess();
                bool assigned = AssignProcessToJobObject(_jobObject, currentProcess);
                if (!assigned)
                {
                    Log.Warning("将父进程添加到作业对象失败，但继续执行");
                }

                _isInitialized = true;
                Log.Information("作业对象初始化成功 - 父进程退出时将自动销毁所有子进程");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"初始化作业对象时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 将进程添加到作业对象
        /// </summary>
        /// <param name="process">要添加的进程</param>
        /// <returns>是否添加成功</returns>
        public static bool AddProcessToJob(Process process)
        {
            try
            {
                if (_jobObject == IntPtr.Zero)
                {
                    Log.Warning("作业对象未初始化，无法添加进程");
                    return false;
                }

                if (process == null || process.HasExited)
                {
                    Log.Warning("进程无效或已退出，无法添加到作业对象");
                    return false;
                }

                bool success = AssignProcessToJobObject(_jobObject, process.Handle);
                if (success)
                {
                    Log.Information($"进程 {process.Id} 已添加到作业对象");
                }
                else
                {
                    Log.Warning($"将进程 {process.Id} 添加到作业对象失败");
                }

                return success;
            }
            catch (Exception ex)
            {
                Log.Error($"添加进程到作业对象时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 清理作业对象
        /// </summary>
        public static void Cleanup()
        {
            try
            {
                if (_jobObject != IntPtr.Zero)
                {
                    Log.Information("正在清理作业对象...");
                    CloseHandle(_jobObject);
                    _jobObject = IntPtr.Zero;
                    _isInitialized = false;
                    Log.Information("作业对象已清理");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"清理作业对象时发生异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查作业对象是否已初始化
        /// </summary>
        public static bool IsInitialized => _isInitialized;

        /// <summary>
        /// 获取作业对象句柄（用于调试）
        /// </summary>
        public static IntPtr JobHandle => _jobObject;
    }
}
