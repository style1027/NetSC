#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    // 在/help指令中是否能被发现
    public enum DisplayType{
        All,                         // 所有人都可以看到命令介绍
        Authority,              // 权限到达就可查看
        NoDisplay             // 不可查看
    }
    public abstract class AbstractProcessCmd
    {
        // 命令，例如: help
        public abstract string Cmd { get; }
        // 命令的介绍，例如: /help (数字) - 查看帮助
        public abstract string Introduce { get;}
        // 使用的等级
        // 一般来说 0:普通用户  1:vip   2:svip  100:管理员，有需要额外的自行改即可
        public abstract int AuthLevel { get; }
        // 是否可以在 help 指令中发现命令
        public abstract DisplayType Display { get; }

        protected string m_username;
        protected NetNode m_netNode;
        protected IClient m_client;
        protected string[] m_messageDatas;
        protected bool m_isServer;

        /// <summary>
        /// 处理命令
        /// </summary>
        /// <param name="username">用户名</param>
        /// <param name="netNode">网络</param>
        /// <param name="client">客户端连接对象</param>
        /// <param name="messageDatas">消息命令</param>
        /// <param name="isServer">是否是服务器发的指令</param>
        public virtual void Process(string username, NetNode netNode, IClient client, string[] messageDatas, bool isServer = false)
        {
            m_username = username;
            m_netNode = netNode;
            m_client = client;
            m_messageDatas = messageDatas;
            m_isServer = isServer;
            ProcessCmd();
        }

        public abstract void ProcessCmd();

        public void SendMessage(string title, string message)
        {
            if(m_isServer == true)
            {
                Console.WriteLine($"[{title}]: {message}");
            }
            else
            {
                var messagePackget = new MessagePackage(title, message, 0, null);
                messagePackget.To = m_client;
                m_netNode.QueuePackage(messagePackget);
            }
        }
        // 下面保留接口，还未实现

        // 每次开启服务器的时候调用
        public abstract void Load();
        // 结束服务器的时候调用
        public abstract void Close();
    }
}

#endif