using Engine;
using Game.IPC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public class IpcLogSink : ILogSink
    {
        public void Log(LogType type, string message)
        {
            if (IPCManager.IsIPClient)
            {
                IpcMessage ipcMessage = new IpcMessage
                {
                    Type = IpcCommandType.Log,
                    Content = $"{message}"
                };
                IPCManager.SendIPCMessage(ipcMessage);
            }
        }
    }
}
