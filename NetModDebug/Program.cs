using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace NetModDebug
{
    public class Program
    {
        private int DebugPort;
        private string DebugIp;
        private NetManager manager;
        private EventBasedNetListener listener;
        private bool isServer;
        private int Timeout = 900 * 1000;
        private static bool isExit;
        private static string Magic = "debug request";
        public delegate bool ControlCtrlDelegate(int CtrlType);
        private static List<NetDataWriter> writers = new List<NetDataWriter>();
        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ControlCtrlDelegate HandlerRoutine, bool Add);
        private static ControlCtrlDelegate cancelHandler = new ControlCtrlDelegate(HandlerRoutine);
        public static bool HandlerRoutine(int CtrlType)
        {
            isExit = true;
            return false;
        }
        public Program()
        {

        }

        public static void Main()
        {
            SetConsoleCtrlHandler(cancelHandler, true);
            Program program = new Program();
            program.Initialize();
            Console.WriteLine("请输入模式(1服务器2客户端[默认]):");
            string s = Console.ReadLine();
            program.isServer = s == "1";
            Console.WriteLine("请输入IP(默认127.0.0.1):");
            s = Console.ReadLine();
            if (!string.IsNullOrEmpty(s)) program.DebugIp = s;
            else program.DebugIp = "127.0.0.1";
            Console.WriteLine("请输入端口(默认6663):");
            s = Console.ReadLine();
            if (!string.IsNullOrEmpty(s))
            {
                int.TryParse(s, out int p);
                program.DebugPort = p;
            }
            else program.DebugPort = 6663;

            if (program.isServer)
            {
                program.startDebugServer();
            }
            else
            {
                program.startDebugClient();
            }
            Task.Run(delegate {
                while (!isExit)
                {
                    lock (writers)
                    {
                        foreach (var w in writers) program.manager.SendToAll(w, DeliveryMethod.ReliableOrdered);
                        writers.Clear();
                    }
                    program.manager.PollEvents();
                    Thread.Sleep(20);
                }
            });
            while ((s = Console.ReadLine()) != null)
            {
                Console.WriteLine("[input]:" + s);
            }
        }

        public void Initialize()
        {
            listener = new EventBasedNetListener();
            listener.ConnectionRequestEvent += ConnectionRequestEvent;
            listener.NetworkReceiveUnconnectedEvent += HanldeUnconnectedEvent;
            listener.NetworkReceiveEvent += NetworkReceiveEvent;
            listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
            listener.DeliveryEvent += DeliveryEvent;
            manager = new NetManager(listener)
            {
                DisconnectTimeout = Timeout,
                ReuseAddress = true
            };
        }
        public byte[] ReadFile(string path)
        {
            FileStream fileStream = new FileStream(path, FileMode.Open);
            byte[] data = new byte[fileStream.Length];
            fileStream.Read(data, 0, (int)fileStream.Length);
            return data;
        }
        private void startDebugServer()
        {
            try
            {
                manager.Start(DebugPort);//调式端口
                isServer = true;
                RegitserFileChange();
                Console.WriteLine($"已开启同步服务端口{DebugPort}");
            }
            catch
            {
                Console.WriteLine($"开启同步服务端口{DebugPort}失败");
            }
        }

        private void startDebugClient()
        {
            Console.WriteLine($"正在连接到同步服务器{DebugIp}:{DebugPort}");
            manager.Start();
            var writer = new NetDataWriter();
            writer.Put(Magic);
            manager.Connect(DebugIp, DebugPort, writer);
        }

        private void RegitserFileChange()
        {
            FileSystemWatcher watcher = new FileSystemWatcher();
            watcher.Path = AppDomain.CurrentDomain.BaseDirectory;
            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
            watcher.IncludeSubdirectories = true;//监视子目录
            watcher.Created += (a, b) => {
                Send(w => {
                    w.Put((byte)1);
                    bool isFile = File.Exists(b.FullPath);
                    w.Put(isFile);
                    var data = ReadFile(b.FullPath);
                    w.Put(b.Name);
                    w.PutBytesWithLength(data, 0, data.Length);
                });
            };
            watcher.Changed += (a, b) => {
                Send(w => {
                    bool isFile = File.Exists(b.FullPath);
                    w.Put((byte)2);
                    w.Put(isFile);
                    w.Put(b.Name);
                    if (isFile)
                    {
                        var data = ReadFile(b.FullPath);
                        w.PutBytesWithLength(data, 0, data.Length);
                    }
                });
            };
            watcher.Renamed += (a, b) => {
                Send(w => {
                    w.Put((byte)3);
                    bool isFile = File.Exists(b.FullPath);
                    w.Put(isFile);
                    w.Put(b.OldName);
                    w.Put(b.Name);
                });
            };
            watcher.Deleted += (a, b) => {
                Send(w => {
                    w.Put((byte)4);
                    w.Put(b.Name);
                });
            };
            watcher.EnableRaisingEvents = true;
        }
        private void Send(Action<NetDataWriter> action)
        {
            NetDataWriter writer = new NetDataWriter();
            action?.Invoke(writer);
            manager.SendToAll(writer, DeliveryMethod.ReliableOrdered);
        }
        /// <summary>
        /// 连接请求事件，只有服务端生效
        /// </summary>
        /// <param name="request"></param>
        private void ConnectionRequestEvent(ConnectionRequest request)
        {
            var s = request.Data.GetString();
            if (s == Magic)
            {
                var peer = request.Accept();
                NetDataWriter writer = new NetDataWriter();
                writer.Put((byte)5);
                peer.Send(writer, DeliveryMethod.ReliableOrdered);
                Console.WriteLine($"客户端{request.RemoteEndPoint.Address}已加入");
            }
        }

        /// <summary>
        /// 数据接收事件
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="reader"></param>
        /// <param name="deliveryMethod"></param>
        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            byte type = reader.GetByte();
            string name;
            byte[] data; bool isFile;
            string path = AppDomain.CurrentDomain.BaseDirectory;
            switch (type)
            {
                case 1:
                    isFile = reader.GetBool();
                    name = reader.GetString();
                    if (isFile)
                    {
                        data = reader.GetBytesWithLength();
                        Console.WriteLine($"File[{name}] Create");
                        File.WriteAllBytes(Path.Combine(path, name), data);
                    }
                    break;
                case 2:
                    isFile = reader.GetBool();
                    name = reader.GetString();
                    if (isFile)
                    {
                        data = reader.GetBytesWithLength();
                        Console.WriteLine($"File[{name}] Change");
                        string tmp = Path.Combine(path, name);
                        File.WriteAllBytes(tmp, data);
                    }
                    else
                    {
                        string tmp = Path.Combine(path, name);
                        if (!Directory.Exists(tmp)) Directory.CreateDirectory(tmp);
                    }
                    break;
                case 3:
                    isFile = reader.GetBool();
                    name = reader.GetString();
                    var n2 = reader.GetString();
                    if (isFile)
                    {

                        string tmp = Path.Combine(path, name);
                        string tmp2 = Path.Combine(path, n2);
                        Console.WriteLine($"File [{name}] [{n2}] Moved");
                        File.Move(tmp, tmp2);
                    }
                    else
                    {
                        string tmp = Path.Combine(path, name);
                        string tmp2 = Path.Combine(path, n2);
                        Console.WriteLine($"Dir [{name}] [{n2}] Moved");
                        Directory.Move(tmp, tmp2);
                    }

                    break;
                case 4:
                    name = reader.GetString();
                    if (true)
                    {
                        string tmp = Path.Combine(path, name);
                        Console.WriteLine($"File[{name}]  Deleted");
                        File.Delete(tmp);
                    }
                    break;
                case 5:
                    Console.WriteLine("已成功连接到调试服务");
                    Task.Run(delegate {
                        Dictionary<string, string> list = new Dictionary<string, string>();
                        ReadSyncDirFile(AppDomain.CurrentDomain.BaseDirectory, string.Empty,list);
                        NetDataWriter writer = new NetDataWriter();
                        writer.Put(list.Count);
                        foreach (var s in list) { writer.Put(s.Key); writer.Put(s.Value); }
                        lock (writers)
                        {
                            writers.Add(writer);
                        }
                    });
                    Console.WriteLine("正在比较文件");
                    break;
                default:
                    Console.WriteLine($"Unknown Data Type:{type}");
                    break;
            }
        }
        private void ReadSyncDirFile(string basePath, string currentPath, Dictionary<string, string> list)
        {
            string abPath = Path.Combine(basePath, currentPath);
            var dir = Directory.GetDirectories(abPath);
            foreach (var item in dir)
            {
                ReadSyncDirFile(basePath, Path.Combine(currentPath, item), list);
            }
            var file = Directory.GetFiles(abPath);
            foreach (var item in file)
            {
                string rp = Path.Combine(currentPath, item);
                string s = GetMd5(ReadFile(Path.Combine(abPath, rp)));
                list.Add(rp, s);
            }
        }
        public static string GetMd5(byte[] input)
        {
            var md5Hasher = MD5.Create();
            byte[] data = md5Hasher.ComputeHash(input);
            var sBuilder = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                sBuilder.Append(data[i].ToString("x2"));
            }
            return sBuilder.ToString();
        }
        /// <summary>
        /// 连接断开事件，服务端
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="disconnectInfo"></param>
        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Console.WriteLine($"{peer.EndPoint.Address} Disconnected");

        }
        /// <summary>
        /// 连接断开事件，客户端
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="reader"></param>
        /// <param name="messageType"></param>
        private void HanldeUnconnectedEvent(IPEndPoint ip, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            Console.WriteLine($"{ip} Unconnected");
        }
        /// <summary>
        /// 数据发送成功的回调事件
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="userData"></param>
        private void DeliveryEvent(NetPeer peer, object userData)
        {
            Console.WriteLine($"{peer.EndPoint.Address} DeliveryEvent");
        }
        public void Update()
        {
            manager.PollEvents();
        }
    }
}
