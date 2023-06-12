#if NOGUI

using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Game.Server.Event
{
    public interface IMessageEventHandle
    {
        // 优先等级，暂时未实现
        byte FirstLevel { get; }

        void ReceiveMessage(string playerName, NetNode netNode, Client From, string message, byte messageType, out bool External);

        bool EditSignMessage(Point3 point, ComponentPlayer componentPlayer);
    }
    public static class MessageEventManager
    {
        private static List<IMessageEventHandle> HandleList = new List<IMessageEventHandle>();

        public static void AddObject(IMessageEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == false)
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IMessageEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject) == true)
            {
                HandleList.Remove(handleObject);
            }
        }


        public static void ReceiveMessage(string playerName, NetNode netNode, Client From, string message, byte messageType, out bool External)
        {
            bool flag = false;
            foreach (var handler in HandleList)
            {
                try
                {
                    handler.ReceiveMessage(playerName, netNode, From, message, messageType, out bool External2);
                    flag |= External2;
                }
                catch (Exception e)
                {
                    Log.Warning("MessageEventManager.ReceiveMessage:" + e.Message);
                }
            }
            External = flag;
        }

        public static bool EditSignMessage(Point3 point, ComponentPlayer componentPlayer)
        {
            bool pass = true;
            foreach (var handler in HandleList)
            {
                try
                {
                    pass &= handler.EditSignMessage(point, componentPlayer);
                }
                catch (Exception e)
                {
                    Log.Warning("MessageEventManager.EditSignMessage:" + e.Message);
                }
            }
            return pass;
        }
    }
}
#endif