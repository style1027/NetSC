using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using Game;
using Engine;
using Engine.Input;
using System.Runtime.InteropServices;
using Game.NetWork;
using System.IO;
using SimpleJson;
using System.Threading.Tasks;
using System.Xml;
using System.Net.Sockets;
using System.Net;


namespace TerminalEntry
{
    class Program
    {
        private static TerminalLogSink term;
        private static List<Widget> interactives = new List<Widget>();
        private static int last_ls = -1;
        public delegate bool ControlCtrlDelegate(int CtrlType);
        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ControlCtrlDelegate HandlerRoutine, bool Add);
        private static ControlCtrlDelegate cancelHandler = new ControlCtrlDelegate(HandlerRoutine);
        private static List<string> param = new List<string>();
        private static bool IsCheckLogin = false; //是否进行登录验证

        //tcp传递命令
        private static TcpListener commandListener;
      
        private static string configPassword = "1314"; // 默认密码
        public static bool IsWindows()
        {
            string os = Environment.OSVersion.Platform.ToString();
            if (os.ToLower().Contains("win")) return true;
            return false;
        }
        public static bool HandlerRoutine(int CtrlType)
        {
            ProcessExit();
            return false;
        }

        static void Main(string[] args)
        {
            //生成启动脚本
            ScriptGenerator.GenerateScripts();

            if (IsWindows())
            {
                SetConsoleCtrlHandler(cancelHandler, true);
            }
            else
            {
                Console.CancelKeyPress += new ConsoleCancelEventHandler((a, b) => { ProcessExit(); });
            }
            CheckLogin();

            int port = ReadConfigPort("config.xml");
            StartCommandListener(port);
            Console.WriteLine($"终端输入已开始。在端口 {port} 上监听远程命令。");

            ScreensManager.OnEnterScreen += OnEnterScreen;
            Window.Frame += Initialize;
            foreach (var c in args) { param.Add(c); }
            Game.Program.Main();

           
        }
        private static bool ValidatePassword(string clientPassword)
        {
            return clientPassword == configPassword;
        }
        private static int ReadConfigPort(string configFilePath)
        {
            if (!File.Exists(configFilePath))
            {
                // 如果文件不存在，创建一个默认的 config.xml 文件
                CreateDefaultConfigFile(configFilePath);
            }

            try
            {
                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.Load(configFilePath);
                XmlNode commandPortNode = xmlDoc.SelectSingleNode("/Config/CommandPort");
                XmlNode passwordNode = xmlDoc.SelectSingleNode("/Config/Password");

                if (commandPortNode != null)
                {
                    int port = int.Parse(commandPortNode.InnerText);
                    if (port < 1 || port > 65535)
                    {
                        Console.WriteLine("配置文件中的端口号无效，使用默认端口 5612。");
                        port = 5612;
                    }
                    if (passwordNode != null)
                    {
                        configPassword = passwordNode.InnerText;
                    }
                    else
                    {
                        Console.WriteLine("配置文件中未找到 Password 节点，使用默认密码 1314。");
                    }
                    return port;
                }
                else
                {
                    Console.WriteLine("配置文件中未找到 CommandPort 节点，使用默认端口 5612。");
                    return 5612;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"解析配置文件时出错：{ex.Message}，使用默认端口 5612 和默认密码 1314。");
                return 5612;
            }
        }
        private static void CreateDefaultConfigFile(string configFilePath)
        {
            Console.WriteLine($"配置文件 {configFilePath} 未找到，正在创建默认配置文件...");

            XmlDocument xmlDoc = new XmlDocument();
            XmlDeclaration declaration = xmlDoc.CreateXmlDeclaration("1.0", "UTF-8", null);
            xmlDoc.AppendChild(declaration);

            // 创建根节点 <Config>
            XmlElement configElement = xmlDoc.CreateElement("Config");
            xmlDoc.AppendChild(configElement);

            // 创建子节点 <CommandPort>
            XmlElement commandPortElement = xmlDoc.CreateElement("CommandPort");
            commandPortElement.InnerText = "5612"; // 默认端口号
            configElement.AppendChild(commandPortElement);

            // 创建子节点 <Password>
            XmlElement passwordElement = xmlDoc.CreateElement("Password");
            passwordElement.InnerText = "1314"; // 默认密码
            configElement.AppendChild(passwordElement);

            // 保存到文件
            xmlDoc.Save(configFilePath);
            Console.WriteLine($"默认配置文件已创建，端口号设置为 5612，密码设置为 1314。");
        }
        private static void StartCommandListener(int port)
        {
            commandListener = new TcpListener(IPAddress.Any, port);
            commandListener.Start();

            // 获取本地 IP 地址
            string localIP = GetLocalIPAddress();
            Console.WriteLine($"命令监听服务已启动，IP: {localIP}, 端口：{port}");

            Task.Run(async () =>
            {
                while (true)
                {
                    TcpClient client = await commandListener.AcceptTcpClientAsync();
                    HandleClient(client);
                }
            });
        }

        private static string GetLocalIPAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
                throw new Exception("没有找到有效的 IPv4 地址");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取本地 IP 地址时出错：{ex.Message}");
                return "127.0.0.1"; // 默认返回本地回环地址
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            using (NetworkStream stream = client.GetStream())
            using (StreamReader reader = new StreamReader(stream))
            using (StreamWriter writer = new StreamWriter(stream))
            {
                writer.AutoFlush = true;
                string message = reader.ReadLine();
                if (message != null)
                {
                    // 解析协议格式：password <密码> command <命令>
                    string password = null;
                    string command = null;

                    // 查找 password 标记
                    int passwordIndex = message.IndexOf("password ");
                    if (passwordIndex >= 0)
                    {
                        // 跳过 "password " 标记
                        int passwordStart = passwordIndex + 9;
                        // 查找 command 标记
                        int commandIndex = message.IndexOf(" command ", passwordStart);

                        if (commandIndex > passwordStart)
                        {
                            // 提取密码部分
                            password = message.Substring(passwordStart, commandIndex - passwordStart);
                            // 提取命令部分（跳过 " command " 标记）
                            command = message.Substring(commandIndex + 9);
                        }
                        else
                        {
                            // 没有找到 command 标记，尝试提取整个密码
                            password = message.Substring(passwordStart);
                        }
                    }
                    else
                    {
                        // 没有 password 标记，尝试查找 command 标记
                        int commandIndex = message.IndexOf("command ");
                        if (commandIndex >= 0)
                        {
                            command = message.Substring(commandIndex + 8);
                        }
                        else
                        {
                            // 没有任何标记，整个消息作为命令
                            command = message;
                        }
                    }

                    // 处理密码逻辑
                    if (!string.IsNullOrEmpty(password))
                    {
                        // 客户端提供了密码，进行验证
                        if (ValidatePassword(password))
                        {
                            Console.WriteLine("密码验证通过，处理命令...");
                            if (!string.IsNullOrEmpty(command))
                            {
                                ProcessLine(command);
                                writer.WriteLine("密码正确。命令已执行。");
                            }
                            else
                            {
                                writer.WriteLine("密码正确，但未提供命令。");
                            }
                        }
                        else
                        {
                            Console.WriteLine("密码验证失败，拒绝命令！");
                            writer.WriteLine("密码错误，请重新输入。");
                        }
                    }
                    else
                    {
                        // 客户端未提供密码，检查 configPassword 是否为空
                        if (string.IsNullOrEmpty(configPassword))
                        {
                            // configPassword 为空，允许执行命令
                            Console.WriteLine("未设置密码，允许执行命令...");
                            if (!string.IsNullOrEmpty(command))
                            {
                                ProcessLine(command);
                                writer.WriteLine("命令已执行（未设置密码）。");
                            }
                            else
                            {
                                writer.WriteLine("未提供命令。");
                            }
                        }
                        else
                        {
                            // configPassword 不为空，拒绝执行命令
                            Console.WriteLine("已设置密码，拒绝无密码命令！");
                            writer.WriteLine("服务器已设置密码，拒绝无密码命令。");
                        }
                    }
                }
            }
        }

        private static void ProcessExit()
        {
            Console.WriteLine("stopping server...");
            if (ScreensManager.CurrentScreen != null)
            {
                ScreensManager.CurrentScreen.Leave();
            }
            Window.Close();
        }

        private static void Initialize()
        {
            int frameNum = Time.FrameIndex;
            if (frameNum == 0)
            {
                term = new TerminalLogSink(ProcessLine, ProcessExit);
                Log.AddLogSink(term);
                Window.Frame -= Initialize;
            }
        }
        private static void OnEnterScreen()
        {
            // 尝试清理控制台输出
            Console.Clear();

            // 重置上一个任务
            term.DropTask(last_ls);

            // 检查当前屏幕是否为NetPlayScreen
            if (ScreensManager.CurrentScreen is NetPlayScreen)
            {
                Console.WriteLine("无法连接到服务器。");
                Window.Close();
                return;
            }

            // 触发命令'ls'，列出当前屏幕的选项
            last_ls = term.TriggerCmd("ls", 20);

            // 检查当前屏幕是否为PlayScreen
            if (ScreensManager.CurrentScreen is PlayScreen playScreen)
            {
                // 检查是否存在AutorunWorldDirectory.txt文件
                string autorunFilePath = "AutorunWorldDirectory.txt";
                if (!File.Exists(autorunFilePath))
                {
                    // 如果文件不存在，创建一个空文件
                    File.Create(autorunFilePath).Dispose();
                }

                // 读取文件内容
                string worldPath = File.ReadAllText(autorunFilePath).Trim();

                // 检查文件内容是否为空
                if (!string.IsNullOrWhiteSpace(worldPath))
                {
                    // 如果文件内容不为空，尝试加载指定的存档路径
                    if (worldPath.StartsWith("app:/"))
                    {
                        // 加载路径
                        var worldInfo = WorldsManager.GetWorldInfo(worldPath);
                        if (worldInfo != null)
                        {
                            playScreen.Play(worldInfo);
                        }
                        else
                        {
                            Log.Information("无效的存档路径: " + worldPath);
                        }
                    }
                    else
                    {
                        Log.Information("无效的存档路径: " + worldPath);
                    }
                }

                // 如果文件为空，或者路径无效，则检查参数列表
                if (string.IsNullOrWhiteSpace(worldPath) || !worldPath.StartsWith("app:/") || WorldsManager.GetWorldInfo(worldPath) == null)
                {
                    if (param.Count > 0)
                    {
                        foreach (var item in param)
                        {
                            string[] arr = item.Split(new char[] { '=' });
                            if (arr.Length == 2 && arr[0] == "world")
                            {
                                int position;
                                if (int.TryParse(arr[1], out position) && position > 0)
                                {
                                    position -= 1; // 数组索引从0开始
                                    WorldsManager.UpdateWorldsList();
                                    if (position < WorldsManager.WorldInfos.Count)
                                    {
                                        playScreen.Play(WorldsManager.WorldInfos[position]);
                                    }
                                    else
                                    {
                                        Log.Information("不存在的存档坐标: " + position);
                                    }
                                }
                            }
                        }
                        param.Clear();
                    }
                }
            }
        }

        public static void ProcessHelp()
        {
            Console.WriteLine("=========================================================");
            Console.WriteLine("=====================SC服务器指令列表====================");
            Console.WriteLine("=========================================================");
            Console.WriteLine("[help]                                           查看帮助");
            Console.WriteLine("[ls]                                     显示当前界面选项");
            Console.WriteLine("[click 0]                             点击界面序号0的选项");
            Console.WriteLine("[text 0 1234]                   输入1234到界面序号0的选项");
            Console.WriteLine("[back]                                       执行界面返回");
            Console.WriteLine("[pws]                                    查看当前屏幕名称");
            Console.WriteLine("[stop]                                   关闭服务器并退出");
            Console.WriteLine("[say 1234]                             发送1234到全服消息");
            Console.WriteLine("[pl]                                     显示在线玩家列表");
            Console.WriteLine("[cl]                                   显示在线客户端列表");
            Console.WriteLine("[rpl 0]                                   踢出序号0的玩家");
            Console.WriteLine("[cpl]                                      清空服务器玩家");
            Console.WriteLine("[bpl]                                  显示黑名单玩家列表");
            Console.WriteLine("[abp 0]                           将序号0的玩家移至黑名单");
            Console.WriteLine("[cbp 0]                           将序号0的玩家移出黑名单");
            Console.WriteLine("[anmp 0]                                将序号0的玩家禁言");
            Console.WriteLine("[rnmp 0]                            将序号0的玩家解除禁言");
            Console.WriteLine("[amg 0]                           将序号0的玩家设为管理员");
            Console.WriteLine("[rmg 0]                           将序号0的玩家取消管理员");
            Console.WriteLine("[paw 1234]                                   设置进服密码");
            Console.WriteLine("[backup]                                         备份存档");
            Console.WriteLine("[save]                                           保存存档");
            Console.WriteLine("[exit]                                           退出存档");
            Console.WriteLine("[logout]                                         登出账号");
            Console.WriteLine("[clr]                                  释放服务器无用内存");
            Console.WriteLine("[clr_login]                        清除本地化账号登录缓存");
            Console.WriteLine("[close 9 例行维护]   9s后关闭服务器并全服弹窗通知例行维护");
            Console.WriteLine("=========================================================");
            Console.WriteLine("=====================启动参数============================");
            Console.WriteLine("=========================================================");
            Console.WriteLine("[world=1]                   快速启动存档列表中第1个的存档");
        }

        private static void ProcessClick(Command cmd)
        {
            int first;
            for (int i = 0; i < interactives.Count; i++)
            {
                Console.WriteLine($"[{i}] {FindAllText(interactives[i])}");
            }
            if (cmd.ReadArg(out first))
            {
                if (first < 0 || first >= interactives.Count)
                {
                    Console.WriteLine("cannot find widget with index: " + first);
                }
                else
                {
                    //var widget = interactives[first];
                    //term.QueueEvent(() => Click(widget));
                    //Console.WriteLine("success");
                    //last_ls = term.TriggerCmd("ls", 6);
                    var widget = interactives[first];

                    // 如果控件是 ListPanelWidget 的子控件，滚动到目标位置
                    if (widget.ParentWidget is ListPanelWidget listPanel)
                    {
                        // 计算目标控件的索引
                        int targetIndex = listPanel.m_widgetsByIndex.FirstOrDefault(kvp => kvp.Value == widget).Key;

                        // 滚动到目标控件的位置
                        if (targetIndex >= 0)
                        {
                            listPanel.ScrollPosition = targetIndex * listPanel.ItemSize;
                            listPanel.CreateListWidgets(listPanel.ActualSize.Y); // 更新可见控件
                        }
                    }

                    // 确保控件现在在屏幕上可见
                    if (widget.IsVisible)
                    {
                        term.QueueEvent(() => Click(widget));
                        Console.WriteLine("success");
                        last_ls = term.TriggerCmd("ls", 6);
                    }
                    else
                    {
                        Console.WriteLine("Widget is not visible and cannot be clicked.");
                        Console.WriteLine("fail");
                        last_ls = term.TriggerCmd("ls", 6);
                    }

                }
            }
        }

        private static void ProcessTouch(Command cmd)
        {
            int first;
            if (cmd.ReadArg(out first))
            {
                if (first < 0 || first >= interactives.Count)
                {
                    Console.WriteLine("cannot find widget with index: " + first);
                }
                else
                {
                    var widget = interactives[first];
                    Console.WriteLine(widget.ActualSize);
                    Console.WriteLine(widget.GlobalTransform.Translation);
                }
            }
        }

        private static void ProcessText(Command cmd)
        {
            var args = new string[2];
            if (cmd.ReadArgs(args))
            {
                Widget widget;
                if (int.TryParse(args[0], out int i))
                {
                    if (i < 0 || i >= interactives.Count)
                    {
                        Console.WriteLine("cannot find widget with index: " + i);
                        return;
                    }
                    else
                    {
                        widget = interactives[i];
                    }
                }
                else
                {
                    widget = FindContainerInFocus().Children.Find<Widget>(args[0], false);
                    if (widget == null)
                    {
                        Console.WriteLine("cannot find text box with name: " + args[0]);
                        return;
                    }
                }
                if (widget is TextBoxWidget)
                {
                    (widget as TextBoxWidget).Text = args[1];
                }
                else
                {
                    Console.WriteLine("failed");
                }
            }
        }

        private static void ProcessClose(Command cmd)
        {
            if (GameManager.Project != null)
            {
                var args = new string[2];
                if (cmd.ReadArgs(args))
                {
                    int.TryParse(args[0], out int time);
                    if (time <= 0) time = 15;
                    Game.NetWork.CommonLib.Net.QueuePackage(new Game.NetWork.Packages.PlayerDataPackage(time, args[1]));
                    Console.WriteLine("服务器将于" + time + "秒后关闭");
                    Time.QueueTimeDelayedExecution(Time.FrameStartTime + time, delegate { ProcessExit(); });
                }
            }
            else Console.WriteLine("操作失败，Project未加载");
        }

        private static void ProcessBugle(Command cmd)
        {
            if (GameManager.Project != null)
            {
                var args = new string[3];
                if (cmd.ReadArgs(args))
                {
                    Game.NetWork.Packages.PlayerDataPackage playerDataPackage = new Game.NetWork.Packages.PlayerDataPackage();
                    playerDataPackage.m_type = Game.NetWork.Packages.PlayerDataPackage.DataType.Bugle;
                    playerDataPackage.m_bugleTitle = args[0];
                    playerDataPackage.m_bugleContent = args[1];
                    playerDataPackage.m_playerGuid = Guid.Empty;

                    if (Guid.TryParse(args[2], out Guid value))
                    {
                        playerDataPackage.m_playerGuid = value;
                    }

                    CommonLib.Net.QueuePackage(playerDataPackage);
                    string msg = playerDataPackage.m_playerGuid == Guid.Empty ? "全体" : playerDataPackage.m_playerGuid.ToString();
                    Console.WriteLine($"公告【{args[0]}】已发送，发送对象：{msg}");
                }
            }
            else Console.WriteLine("操作失败，Project未加载");
        }

        private static void ProcessBack()
        {
            FindContainerInFocus().Input.Back = true;
            FindContainerInFocus().Update();
            Console.WriteLine("success");
        }

        private static void ProcessPws()
        {
            Console.WriteLine(ScreensManager.GetScreenName(ScreensManager.CurrentScreen));
        }

        private static void ProcessLs()
        {
            if (FindDialog(out Dialog d))
            {
                Console.WriteLine(FindAllText(d));
                ListInteractive(d.Children);
            }
            else
            {
                ListInteractive(FindContainerInFocus().Children);
            }
        }

        private static void ProcessSay(Command cmd)
        {
            var msg = cmd.GetRest();
            if (!string.IsNullOrEmpty(msg))
            {
                if (GameManager.Project != null)
                {
                    GameManager.Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(msg);
                }
                else
                {
                    Console.WriteLine("操作失败，Project未加载");
                }
            }
        }

        private static void ProcessPl()
        {
            if (GameManager.Project != null)
            {
                int i = 0;
                foreach (var pd in GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData)
                {
                    string gl = pd.ServerManager ? "|管理员" : string.Empty;
                    string dataId = pd.Client?.CommunityAccountId ?? "获取失败";
                    Console.WriteLine($"[{i++}]{pd.Name}|{pd.PlayerGUID}|社区ID[{dataId}]{gl}");
                }
            }
        }

        private static void ProcessCl()
        {
            if (GameManager.Project != null)
            {
                int i = 1;
                foreach (var c in CommonLib.Net.Peers)
                {
                    string peer = c.Peer?.EndPoint.ToString() ?? "peer:null";
                    string player = c.PlayerData?.Name ?? "playerData:null";
                    Log.Information($"{i++}.{peer}|{player}");
                }
            }
        }

        private static void ProcessAbp(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var pl = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < pl.PlayersData.Count)
                    {
                        pl.AddBlackList(pl.PlayersData[p]);
                        Console.WriteLine($"已成功将{pl.PlayersData[p].Name}移至黑名单");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessAmg(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var pl = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < pl.PlayersData.Count)
                    {
                        pl.PlayersData[p].ServerManager = true;
                        Console.WriteLine($"已成功将{pl.PlayersData[p].Name}设为管理员");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessRmg(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var pl = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < pl.PlayersData.Count)
                    {
                        pl.PlayersData[p].ServerManager = false;
                        Console.WriteLine($"已成功取消{pl.PlayersData[p].Name}管理员");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessAnmp(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var pl = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < pl.PlayersData.Count)
                    {
                        pl.AddNoMsgList(pl.PlayersData[p]);
                        Console.WriteLine($"已成功将{pl.PlayersData[p].Name}禁言");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessBpl()
        {
            if (GameManager.Project != null)
            {
                int i = 0;
                foreach (var pd in GameManager.Project.FindSubsystem<SubsystemPlayers>().BlackPlayerGuidList)
                {
                    Console.WriteLine($"[{i++}]{pd.Key} {pd.Value}");
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessCbp(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var players = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < players.BlackPlayerGuidList.Count)
                    {
                        var key = players.BlackPlayerGuidList.ElementAt(p).Key;
                        players.BlackPlayerGuidList.Remove(key);
                        Console.WriteLine($"已成功将{key}移出黑名单");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessRnmp(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int p))
                {
                    var players = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (p >= 0 && p < players.NoMsgPlayerGuidList.Count)
                    {
                        var guid = players.NoMsgPlayerGuidList[p];
                        players.NoMsgPlayerGuidList.RemoveAt(p);
                        Console.WriteLine($"已成功将{guid}解除禁言");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessCpl()
        {
            if (GameManager.Project != null)
            {
                var players = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                var playerDatas = new List<PlayerData>(players.PlayersData);
                foreach (var player in playerDatas)
                {
                    players.RemovePlayerData(player, true);
                }
                Console.WriteLine("已成功清空玩家");
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessRpl(Command cmd)
        {
            if (GameManager.Project != null)
            {
                if (int.TryParse(cmd.GetRest(), out int i))
                {
                    var players = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    if (i >= 0 && i < players.PlayersData.Count)
                    {
                        CommonLib.Net.RemoveClient(players.PlayersData[i].Client, "你已被踢出服务器");
                        Console.WriteLine($"已成功踢出玩家{players.PlayersData[i].Name}");
                    }
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessPaw(Command cmd)
        {
            if (GameManager.Project != null)
            {
                string password = cmd.GetRest().Trim();
                GameManager.Project.FindSubsystem<SubsystemGameInfo>().WorldSettings.Password = password;
                Console.WriteLine($"进服密码设置成功:'{password}'");
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessBackup()
        {
            if (GameManager.Project != null)
            {
                try
                {
                    WorldsManager.MakeQuickWorldBackup();
                    Console.WriteLine("存档备份成功");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"存档备份失败: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessSave()
        {
            if (GameManager.Project != null)
            {
                GameManager.SaveProject(true, false);
                Console.WriteLine("存档保存成功");
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessExit1()
        {
            if (GameManager.Project != null)
            {
                GameManager.SaveProject(true, false);
                GameManager.DisposeProject();
                CommonLib.Net.Stop();
                ScreensManager.SwitchScreen("Play");
                Console.WriteLine("存档退出成功");
            }
            else
            {
                Console.WriteLine("操作失败，Project未加载");
            }
        }

        private static void ProcessClrLogin()
        {
            var toRemove = ModsManager.Configs
                .Where(c => c.Key.StartsWith("loginCache"))
                .Select(c => c.Key)
                .ToList();

            foreach (var key in toRemove)
            {
                ModsManager.Configs.Remove(key);
            }

            Console.WriteLine("已清除本地化账号登录缓存");
        }

        private static void ProcessLine(string line)
        {
            if (int.TryParse(line, out int res))
            {
                line = $"click {line}";
            }
            Command cmd = new Command(line);
            if (cmd.Name == null) return;

            Dialog d;
            string[] args;
            switch (cmd.Name)
            {
                case "help":
                    ProcessHelp();
                    break;
                case "click":
                    ProcessClick(cmd);
                    break;
                case "touch":
                    ProcessTouch(cmd);
                    break;
                case "text":
                    ProcessText(cmd);
                    break;
                case "close":
                    ProcessClose(cmd);
                    break;
                case "bugle":
                    ProcessBugle(cmd);
                    break;
                case "back":
                    ProcessBack();
                    break;
                case "pws":
                    ProcessPws();
                    break;
                case "ls":
                    ProcessLs();
                    break;
                case "stop":
                    ProcessExit();
                    break;
                case "say":
                    ProcessSay(cmd);
                    break;
                case "pl":
                    ProcessPl();
                    break;
                case "cl":
                    ProcessCl();
                    break;
                case "abp":
                    ProcessAbp(cmd);
                    break;
                case "amg":
                    ProcessAmg(cmd);
                    break;
                case "rmg":
                    ProcessRmg(cmd);
                    break;
                case "anmp":
                    ProcessAnmp(cmd);
                    break;
                case "clr":
                    GC.Collect();
                    Console.WriteLine("清理成功");
                    break;
                case "bpl":
                    ProcessBpl();
                    break;
                case "cbp":
                    ProcessCbp(cmd);
                    break;
                case "rnmp":
                    ProcessRnmp(cmd);
                    break;
                case "cpl":
                    ProcessCpl();
                    break;
                case "rpl":
                    ProcessRpl(cmd);
                    break;
                case "paw":
                    ProcessPaw(cmd);
                    break;
                case "backup":
                    ProcessBackup();
                    break;
                case "save":
                    ProcessSave();
                    break;
                case "exit":
                    ProcessExit1();
                    break;
                case "clr_login":
                    ProcessClrLogin();
                    break;
                //case "logout":
                //    GameManager.Token = string.Empty;
                //    SettingsManager.CommunityAccessToken = string.Empty;
                //    Console.WriteLine("账号登出成功");
                //    break;
                default:
#if NOGUI
                    if (Game.Server.CmdManager.HandleMessage("系统", CommonLib.Net, null, line, true) == true)
                    {
                        return;
                    }
#endif
                    Console.WriteLine($"unknown command: {cmd.Name}");
                    break;
            }
        }

        private static IEnumerator<TerminalLogSink.Task> Click(Widget widget)
        {
            var pos = widget.GlobalTransform.Translation.XY + widget.ActualSize / 2f;
            Touch.NextBeforeFrame += () => Touch.ProcessTouchPressed(0, pos);
            yield return null;
            Touch.NextBeforeFrame += () => Touch.ProcessTouchReleased(0, pos);
        }

        private static ContainerWidget FindContainerInFocus()
        {
            if (FindDialog(out Dialog d))
            {
                return d;
            }
            if (ScreensManager.CurrentScreen != null)
            {
                return ScreensManager.CurrentScreen;
            }
            return ScreensManager.RootWidget;
        }

        private static void ListInteractive(WidgetsList children)
        {
            interactives.Clear();
            foreach (var b in AllChildern(children))
            {
                //b.IsVisible = true; // 强制显示所有控件
                //Console.WriteLine($"Widget: {b.Name}, Type: {b.GetType().Name}, IsEnabled: {b.IsEnabled}, IsVisible: {b.IsVisible}");
                if (!b.IsEnabled || !b.IsVisible) continue;
                if (b is ButtonWidget)
                {
                    Console.WriteLine($"[{interactives.Count}] {FindAllText(b)} : Button");
                    interactives.Add(b);
                }
                else if (b is CheckboxWidget)
                {
                    Console.Write($"[{interactives.Count}] {FindAllText(b)} : Checkbox");
                    if ((b as CheckboxWidget).IsChecked)
                    {
                        Console.WriteLine("  [√]");
                    }
                    else
                    {
                        Console.WriteLine("  [ ]");
                    }
                    interactives.Add((b as CheckboxWidget).m_clickableWidget);
                }
                else if (b is ListPanelWidget)
                {
                    Console.WriteLine($"{b.Name} : ListPanel");
                    Console.WriteLine($"ListPanelWidget: {b.Name}, Children Count: {((ListPanelWidget)b).m_widgetsByIndex.Count}");
                    var list = b as ListPanelWidget;
                    // 索引偏移量
                    var indexOffset = interactives.Count;
                    for (int i = 0; i < list.m_items.Count; i++)
                    {
                        // 获取当前列表项
                        object item = list.m_items[i];

                        // 动态创建控件（确保所有项都被处理）
                        Widget widget = list.ItemWidgetFactory(item);

                        // 如果控件已经存在于 m_widgetsByIndex，则优先使用已存在的控件
                        if (list.m_widgetsByIndex.TryGetValue(i, out Widget existingWidget))
                        {
                            widget = existingWidget;
                        }

                        // 输出控件信息
                        Console.WriteLine($"[{i + indexOffset}]:\n{FindAllText(widget)}");
                        if (list.SelectedIndex == i)
                        {
                            Console.WriteLine("  [√]");
                        }
                        else
                        {
                            Console.WriteLine("  [ ]");
                        }

                        // 避免重复添加控件到 interactives
                        if (!interactives.Contains(widget))
                        {
                            interactives.Add(widget);
                        }

                    }
                    int ab = 0;
                }
                else if (b is TextBoxWidget)
                {
                    Console.WriteLine($"[{interactives.Count}] {FindAllText(b)} ({(b as TextBoxWidget).Text}) : TextBox");
                    interactives.Add(b);
                }
            }
        }

        private static bool FindDialog(out Dialog dialog)
        {
            dialog = DialogsManager.Dialogs.LastOrDefault();
            return dialog != null;
        }

        private static IEnumerable<Widget> AllChildern(WidgetsList widgets)
        {
            int num = 0;
            foreach (var w in widgets)
            {
                num++;
                if (w.Name == null)
                    w.Name = w.ParentWidget.Name == null ? "" : w.ParentWidget.Name + num;
                yield return w;
                var container = w as ContainerWidget;
                if (container != null)
                {
                    foreach (var w2 in container.AllChildren)
                    {
                        num++;
                        if (w2.Name == null)
                            w2.Name = w2.ParentWidget.Name == null ? "" : w2.ParentWidget.Name + num;
                        yield return w2;
                    }
                }
            }
        }

        private static string FindAllText(Widget w)
        {
            if (w is LabelWidget)
            {
                return (w as LabelWidget).Text;
            }
            bool flag = false;
            string res = "";
            if (w is ContainerWidget)
            {
                foreach (var w2 in (w as ContainerWidget).AllChildren)
                {
                    if (w2 is LabelWidget)
                    {
                        if (flag) res += '\n';
                        res += (w2 as LabelWidget).Text;
                        flag = true;
                    }
                }
            }
            if (string.IsNullOrEmpty(res) || res == "...") return w.Name;
            return res;
        }

        public static void FireEvent(object obj, string eventName, params object[] eventParams)
        {
            MulticastDelegate eventDelagate =
                  (MulticastDelegate)obj.GetType().GetField(eventName,
                   BindingFlags.Instance | BindingFlags.Public |
                   BindingFlags.NonPublic).GetValue(obj);

            Delegate[] delegates = eventDelagate.GetInvocationList();

            foreach (Delegate dlg in delegates)
            {
                dlg.Method.Invoke(dlg.Target, eventParams);
            }
        }

        private static void CheckLogin()
        {
            if (!IsCheckLogin) return;
            if (GetSettingValue() == ModsManager.GetMd5(GetMachineID.GetMachineGuid() + "yan")) return;

            string loginFilePath = "login_info.txt";

            // 如果文件不存在，自动创建并让用户手动输入一次
            if (!File.Exists(loginFilePath))
            {
                string defaultUser = "default_username";
                string defaultPass = "default_password";
                string defaultCode = "";

                string content = $"user={defaultUser}\npass={defaultPass}\ncode={defaultCode}";
                try
                {
                    File.WriteAllText(loginFilePath, content);
                    Console.WriteLine($"已创建登录信息模板文件：{loginFilePath}");
                    Console.WriteLine("请输入一次用户名、密码（验证码可空）以进行登录（成功后将自动保存）。");
                    //立刻让用户手动输入一次
                    TryLoginFromFileOrPrompt(loginFilePath, true);
                    return; // 防止下面再调用一次
                }
                catch (Exception e)
                {
                    Console.WriteLine($"创建文件出错：{e.Message}");
                    Console.ReadKey();
                    Environment.Exit(0);
                }
            }

            // 文件已存在，正常尝试自动登录
            TryLoginFromFileOrPrompt(loginFilePath, false);
        }


        // 新增方法：尝试登录逻辑
        private static void TryLoginFromFileOrPrompt(string loginFilePath, bool isRetry)
        {
            try
            {
                string userno = "", password = "", code = "";

                if (!isRetry)
                {
                    // 读取 login_info.txt 文件
                    string[] lines = File.ReadAllLines(loginFilePath);
                    foreach (string line in lines)
                    {
                        string[] parts = line.Split('=');
                        if (parts.Length == 2)
                        {
                            switch (parts[0].Trim().ToLower())
                            {
                                case "user": userno = parts[1].Trim(); break;
                                case "pass": password = parts[1].Trim(); break;
                                case "code": code = parts[1].Trim(); break;
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine("请输入用户名:");
                    userno = Console.ReadLine()?.Trim() ?? "";
                    Console.WriteLine("请输入密码:");
                    password = Console.ReadLine()?.Trim() ?? "";
                    Console.WriteLine("请输入验证码（如无则直接回车）:");
                    code = Console.ReadLine()?.Trim() ?? "";
                }

                if (!string.IsNullOrEmpty(userno) && !string.IsNullOrEmpty(password))
                {
                    var para = new Dictionary<string, string>
     {
         { "user", userno },
         { "pass", password }
     };
                    if (!string.IsNullOrEmpty(code)) para.Add("code", code);

                    WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/login", para, null, new MemoryStream(), new CancellableProgress(),
                    result =>
                    {
                        try
                        {
                            var streamReader = new StreamReader(new MemoryStream(result));
                            var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());
                            if (json["code"].ToString() == "200")
                            {
                                var data = (JsonObject)json["data"];
                                string[] roleSet = data["role"].ToString().Split(',');
                                if (roleSet.Contains("1") || roleSet.Contains("12"))
                                {
                                    Console.WriteLine("身份验证通过");
                                    ScreensManager.OnEnterScreen += WriteOnlineAccessToken;

                                    // 如果是手动输入，保存信息到 login_info.txt
                                    if (isRetry)
                                    {
                                        try
                                        {
                                            string saveContent = $"user={userno}\npass={password}\ncode={code}";
                                            File.WriteAllText(loginFilePath, saveContent);
                                            Console.WriteLine("已将登录信息保存到 login_info.txt");
                                        }
                                        catch (Exception ex)
                                        {
                                            Console.WriteLine("保存登录信息失败：" + ex.Message);
                                        }
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("身份验证失败，已终止程序");
                                    Console.ReadKey();
                                    Environment.Exit(0);
                                }
                            }
                            else
                            {
                                string errorCode = json["code"]?.ToString();
                                string errorMsg = json["msg"]?.ToString() ?? "未知错误";

                                switch (errorCode)
                                {
                                    case "300":
                                        Console.WriteLine("登录失败：不存在的用户");
                                        break;
                                    case "301":
                                        Console.WriteLine("登录失败：密码错误");
                                        break;                                   
                                    default:
                                        Console.WriteLine($"登录失败：{errorMsg}（错误码：{errorCode}）");
                                        break;
                                }

                                if (!isRetry)
                                {
                                     Console.WriteLine("自动登录失败，您可以手动输入登录信息。");
                                    TryLoginFromFileOrPrompt(loginFilePath, true);
                                }
                                else
                                {
                                    Console.WriteLine(json["msg"].ToString() + "，已终止程序");
                                    Console.ReadKey();
                                    Environment.Exit(0);
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine("接口处理异常：" + e.Message);
                            Console.ReadKey();
                            Environment.Exit(0);
                        }
                    },
                    e =>
                    {
                        if (!isRetry)
                        {
                            Console.WriteLine("自动登录失败，您可以手动输入登录信息。");
                            TryLoginFromFileOrPrompt(loginFilePath, true);
                        }
                        else
                        {
                            Console.WriteLine("登录验证异常：" + e.Message);

                            if (e.Message.Contains("NameResolutionFailure") || e.Message.Contains("No such host"))
                                Console.WriteLine("提示：无法连接服务器，请检查网络或服务地址是否正确。");
                            else if (e.Message.Contains("Timeout"))
                                Console.WriteLine("提示：连接超时，服务器可能繁忙或您的网络不稳定。");
                            Console.ReadKey();
                            Environment.Exit(0);
                        }
                    });
                }
                else
                {
                    Console.WriteLine("用户名或密码为空");
                    Console.ReadKey();
                    Environment.Exit(0);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("读取登录信息失败：" + e.Message);
                Console.ReadKey();
                Environment.Exit(0);
            }
        }

        public static void WriteOnlineAccessToken()
        {
            if (ScreensManager.CurrentScreen is PlayScreen)
            {
                SettingsManager.OnlineAccessToken = ModsManager.GetMd5(GetMachineID.GetMachineGuid() + "yan");
                SettingsManager.SaveSettings();
                ScreensManager.OnEnterScreen -= WriteOnlineAccessToken;
            }
        }

        public static string GetSettingValue()
        {
            string filePath = "settings.xml";
            if (!File.Exists(filePath))
            {
                return string.Empty;
            }

            XmlDocument xmlDoc = new XmlDocument();
            string settingName = "OnlineAccessToken";
            try
            {
                xmlDoc.Load(filePath);
                XmlNode settingsNode = xmlDoc.SelectSingleNode("/Settings");
                XmlNode settingNode = settingsNode.SelectSingleNode($"Setting[@Name='{settingName}']");
                return settingNode.Attributes["Value"].InnerText;
            }
            catch (Exception e)
            {
                Log.Error("读取配置文件失败:" + e);
                return string.Empty;
            }
        }
        private class Command
        {
            int currentIndex = 0;
            string[] args;

            public readonly string Name;

            public Command(string str)
            {
                args = str.Split(new char[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                ReadArg(out Name);
            }

            public bool ReadArg(out int res)
            {
                string str;
                if (ReadArg(out str))
                {
                    try
                    {
                        res = int.Parse(str);
                        return true;
                    }
                    catch
                    {
                    }
                }
                res = 0;
                return false;
            }

            public bool ReadArg(out string res)
            {
                if (currentIndex < args.Length)
                {
                    res = args[currentIndex].Trim();
                    currentIndex++;
                    return true;
                }
                res = null;
                return false;
            }

            public bool ReadArgs(string[] ress, bool printError = true)
            {
                for (int i = 0; i < ress.Length; i++)
                {
                    if (!ReadArg(out ress[i]))
                    {
                        if (printError) Console.WriteLine("{0} expected {1} arguments", Name, ress.Length);
                        return false;
                    }
                }
                return true;
            }

            public string GetRest()
            {
                var res = new StringBuilder();
                while (currentIndex < args.Length)
                {
                    res.Append(args[currentIndex].Trim());
                    res.Append(' ');
                    currentIndex++;
                }
                return res.ToString();
            }

        }
    }
}
