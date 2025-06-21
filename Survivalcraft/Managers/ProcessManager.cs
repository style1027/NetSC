using Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public class ProcessManager
    {
        public static async Task StartClientProcessAsync()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;

                // 启动子进程
                var clientProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = "--IPCLIENT --NOGUI",
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };

                Log.Information("启动客户端进程...");
                clientProcess.Start();

                // 等待一段时间确保进程启动
                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                Log.Error($"启动客户端进程失败: {ex.Message}");
            }
        }
    }
}
