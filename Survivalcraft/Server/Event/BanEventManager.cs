#if NOGUI

using Engine;
using Game.NetWork;
using Game.Server.Event;
using LiteNetLib;
using Newtonsoft.Json;
using SimpleJson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    public interface IBanEventHandle
    {
        byte FirstLevel { get; }
        bool IsBan(string nickname, string id, string ip, NetNode netNode, Client client);

        bool IsBanIp(string ip, NetNode netNode, ConnectionRequest request);
    }

    public static class BanEventManager
    {
        private static List<IBanEventHandle> HandleList = new List<IBanEventHandle>();

        public static void AddObject(IBanEventHandle handleObject)
        {
            if (!HandleList.Contains(handleObject))
            {
                HandleList.Add(handleObject);
            }
        }

        public static void RemoveObject(IBanEventHandle handleObject)
        {
            if (HandleList.Contains(handleObject))
            {
                HandleList.Remove(handleObject);
            }
        }

        public static bool IsBan(string nickname, string id, string ip, NetNode netNode, Client client)
        {
            bool isBan = false;
            foreach (var handler in HandleList)
            {
                try
                {
                    isBan |= handler.IsBan(nickname, id, ip, netNode, client);
                }
                catch (Exception e)
                {
                    Log.Warning("BanEventManager.IsBan:" + e.Message);
                }
            }
            return isBan;
        }

        public static bool IsBanIp(string ip, NetNode netNode, ConnectionRequest request)
        {
            bool isBan = false;
            foreach (var handler in HandleList)
            {
                try
                {
                    isBan |= handler.IsBanIp(ip, netNode, request);
                }
                catch (Exception e)
                {
                    Log.Warning("BanEventManager.IsBanIp:" + e.Message);
                }
            }
            return isBan;
        }
    }
}

#endif