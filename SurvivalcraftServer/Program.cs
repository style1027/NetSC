using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Reflection;
using Game;
using Engine;
using Engine.Input;
using System.Runtime.InteropServices;
using Game.NetWork;
using System.IO;
using SimpleJson;
using System.Xml;
using SurvivalcraftServer.LogSink;
using Random = System.Random;

namespace SurvivalcraftServer;

class Program
{
    private static TerminalLogSink term;
    private static List<Widget> interactives = new List<Widget>();
    private static int last_ls = -1;

    /// <summary>
    /// 配置文件名称
    /// </summary>
    private const string ServerSettingFile = "ServerSetting.json";

    /// <summary>
    /// 服务端配置
    /// </summary>
    private static ServerSetting _setting = new();

    public delegate bool ControlCtrlDelegate(int CtrlType);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleCtrlHandler(ControlCtrlDelegate HandlerRoutine, bool Add);

    private static ControlCtrlDelegate cancelHandler = new ControlCtrlDelegate(HandlerRoutine);
    private static List<string> param = new List<string>();
    private static bool IsCheckLogin = false; //是否进行登录验证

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
        if (IsWindows())
        {
            SetConsoleCtrlHandler(cancelHandler, true);
        }
        else
        {
            Console.CancelKeyPress += new ConsoleCancelEventHandler((a, b) => { ProcessExit(); });
        }

        term = new TerminalLogSink(ProcessLine, ProcessExit);
        Log.AddLogSink(term);

        // 加载服务端配置, 如果配置文件未找到，或配置错误，使用默认的配置
        if (File.Exists(ServerSettingFile))
        {
            var settingJson = File.ReadAllText(ServerSettingFile);
            try
            {
                var parseSetting = JsonSerializer.Deserialize<ServerSetting>(settingJson);
                _setting = parseSetting;
            }
            catch (JsonException e)
            {
                term.Log(LogType.Warning, "服务端配置解析错误，使用默认配置\n" + e);
            }
        }
        else
        {
            term.Log(LogType.Warning, "未找到服务端配置，使用默认配置");
            // 保存服务端配置
            var jsonString = JsonSerializer.Serialize(_setting, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText("ServerSetting.json", jsonString);
        }

        CheckLogin();
        ScreensManager.OnEnterScreen += OnEnterScreen;
        Window.Frame += Initialize;
        foreach (var c in args)
        {
            param.Add(c);
        }

        Game.Program.Launch();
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
            Window.Frame -= Initialize;
        }
    }

    /*
    private static void OnEnterScreen()
    {
        term.DropTask(last_ls);
        last_ls = term.TriggerCmd("ls", 20);
        if (ScreensManager.CurrentScreen is PlayScreen && param.Count > 0)
        {
            foreach (var item in param)
            {
                string[] arr = item.Split(new char[] { '=' });
                if (arr[0] == "world")
                {
                    int position = 0;
                    int.TryParse(arr[1], out position);
                    position -= 1;
                    var screen = ScreensManager.FindScreen<PlayScreen>("Play");
                    WorldsManager.UpdateWorldsList();
                    if (position < WorldsManager.WorldInfos.Count) screen.Play(WorldsManager.WorldInfos[position]);
                    else Log.Information("不存在的存档坐标" + position);
                }
            }
            param.Clear();
        }
    }*/
    private static void OnEnterScreen()
    {
        // 如果输出没有被重定向，尝试清理控制台输出
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }

        // 重置上一个任务
        term.DropTask(last_ls);

        // 检查当前屏幕是否为NetPlayScreen
        if (ScreensManager.CurrentScreen is NetPlayScreen)
        {
            Console.WriteLine("无法连接到服务器。");
            Window.Close();
            return;
        }

        // 判断是否进入了 PlayScreen, 因为大部分初始化操作在进入 PlayScreen 之后已经准备好
        if (ScreensManager.CurrentScreen is PlayScreen playScreen)
        {
            // 检查是否开启自动创建存档，如果是，且指定存档不存在，则创建存档，如果否则跳过
            if (_setting.AutoGenerateWorld)
            {
                if (Storage.DirectoryExists(_setting.WorldPath.Trim()))
                {
                    term.Log(LogType.Information, "存档已存在，尝试更新存档配置");
                    var worldInfo = WorldsManager.GetWorldInfo(_setting.WorldPath);
                    UpdateWorld(worldInfo);
                    term.Log(LogType.Information, "存档配置更新完成");
                }
                else
                {
                    term.Log(LogType.Information, "正在自动生成存档");
                    var worldInfo = CreateNewWorld();
                    term.Log(LogType.Information, $"已生成存档目录 {worldInfo.DirectoryName}");
                }
            }

            // 检查是否开启了自动运行，如果是则自动运行配置存档
            if (_setting.Autorun)
            {
                // 读取文件内容，获取存档路径, 如果存档路径为空自动退出
                var worldPath = _setting.WorldPath.Trim();
                if (string.IsNullOrEmpty(worldPath))
                {
                    term.Log(LogType.Warning, "自动运行存档路径为空, 已终止程序");
                    ProcessExit();
                }

                if (!Storage.DirectoryExists(worldPath))
                {
                    term.Log(LogType.Warning, "自动运行存档不存在, 已终止程序");
                    ProcessExit();
                }

                // 加载指定的存档
                playScreen.Play(WorldsManager.GetWorldInfo(worldPath));
            }
        }
    }

    /// <summary>
    /// 展示帮助信息
    /// </summary>
    private static void ProcessHelp()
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

    /// <summary>
    /// 模拟点击组件
    /// </summary>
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

    /// <summary>
    /// 模拟触摸控件
    /// </summary>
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

    /// <summary>
    /// 模拟输入文本
    /// </summary>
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

    /// <summary>
    /// 延迟 x 秒退出程序
    /// </summary>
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

    /// <summary>
    /// 发送公告
    /// </summary>
    private static void ProcessBugle(Command cmd)
    {
        if (GameManager.Project != null)
        {
            var args = new string[3];
            if (cmd.ReadArgs(args))
            {
                Game.NetWork.Packages.PlayerDataPackage playerDataPackage =
                    new Game.NetWork.Packages.PlayerDataPackage();
                playerDataPackage.m_type = Game.NetWork.Packages.PlayerDataPackage.DataType.Bugle;
                playerDataPackage.m_bugleTitle = args[0];
                playerDataPackage.m_bugleContent = args[1];
                playerDataPackage.m_playerGuid = Guid.Empty;

                if (Guid.TryParse(args[2], out Guid value))
                {
                    playerDataPackage.m_playerGuid = value;
                }

                CommonLib.Net.QueuePackage(playerDataPackage);
                string msg = playerDataPackage.m_playerGuid == Guid.Empty
                    ? "全体"
                    : playerDataPackage.m_playerGuid.ToString();
                Console.WriteLine($"公告【{args[0]}】已发送，发送对象：{msg}");
            }
        }
        else Console.WriteLine("操作失败，Project未加载");
    }

    /// <summary>
    /// 模拟返回
    /// </summary>
    private static void ProcessBack()
    {
        FindContainerInFocus().Input.Back = true;
        FindContainerInFocus().Update();
        Console.WriteLine("success");
    }

    /// <summary>
    /// 输出当前屏幕名称
    /// </summary>
    private static void ProcessPws()
    {
        Console.WriteLine(ScreensManager.GetScreenName(ScreensManager.CurrentScreen));
    }

    /// <summary>
    /// 列出当前屏幕可视控件
    /// </summary>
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

    /// <summary>
    /// 发言
    /// </summary>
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

    /// <summary>
    /// 列出所有在线玩家
    /// </summary>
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

    /// <summary>
    /// 显示在线客户端列表
    /// </summary>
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

    /// <summary>
    /// 将玩家移出黑名单
    /// </summary>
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

    /// <summary>
    /// 设置管理员
    /// </summary>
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

    /// <summary>
    /// 取消管理员
    /// </summary>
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

    /// <summary>
    /// 禁言
    /// </summary>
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

    /// <summary>
    /// 显示黑名单列表
    /// </summary>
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

    /// <summary>
    /// 移出黑名单
    /// </summary>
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

    /// <summary>
    /// 解除禁言
    /// </summary>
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

    /// <summary>
    /// 清空玩家
    /// </summary>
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

    /// <summary>
    /// 将玩家踢出
    /// </summary>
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

    /// <summary>
    /// 设置进服密码
    /// </summary>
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

    /// <summary>
    /// 备份存档
    /// </summary>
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

    /// <summary>
    /// 保存存档
    /// </summary>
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

    /// <summary>
    /// 退出存档
    /// </summary>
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

    /// <summary>
    /// 清除本地账号登录缓存
    /// </summary>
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

    /// <summary>
    /// 处理服务端命令
    /// </summary>
    /// <param name="lineOrigin"> 从终端中接收到的输入的原始命令 </param>
    private static void ProcessLine(string lineOrigin)
    {
        var line = lineOrigin.Trim();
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
                if (Game.Server.CmdManager.HandleMessage("系统", CommonLib.Net, null, line, true) == true)
                {
                    return;
                }

                Console.WriteLine($"unknown command: {cmd.Name}");
                break;
        }
    }

    /// <summary>
    /// 触发点击控件
    /// </summary>
    /// <param name="widget"> 点击控件对象 </param>
    private static IEnumerator<TerminalLogSink.Task> Click(Widget widget)
    {
        var pos = widget.GlobalTransform.Translation.XY + widget.ActualSize / 2f;
        Touch.NextBeforeFrame += () => Touch.ProcessTouchPressed(0, pos);
        yield return null;
        Touch.NextBeforeFrame += () => Touch.ProcessTouchReleased(0, pos);
    }

    /// <summary>
    /// 寻找获得焦点的容器控件
    /// </summary>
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

    /// <summary>
    /// 查找所有可交互的控件列表，并更新到 interactives 列表中
    /// </summary>
    /// <param name="children"> 查找开始的根控件列表 </param>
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
                Console.WriteLine(
                    $"ListPanelWidget: {b.Name}, Children Count: {((ListPanelWidget)b).m_widgetsByIndex.Count}");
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

    /// <summary>
    /// 寻找对话框
    /// </summary>
    /// <param name="dialog"> 寻找到的对话框结果 </param>
    /// <returns> 如果找到返回 true, 否则返回 false </returns>
    private static bool FindDialog(out Dialog dialog)
    {
        dialog = DialogsManager.Dialogs.LastOrDefault();
        return dialog != null;
    }

    /// <summary>
    /// 寻找控件列表的所有子控件
    /// </summary>
    /// <param name="widgets"> 寻找开始的根控件列表 </param>
    /// <returns> 子控件列表 </returns>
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

    /// <summary>
    /// 查找所有文本
    /// </summary>
    /// <param name="w"> 查找的目标控件 </param>
    /// <returns> 所有文本组合成的字符串 </returns>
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

    /// <summary>
    /// FindEvent
    /// </summary>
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

    /// <summary>
    /// 验证登录
    /// </summary>
    private static void CheckLogin()
    {
        if (!_setting.CheckLogin) return;
        if (GetSettingValue() == ModsManager.GetMd5(GetMachineID.GetMachineGuid() + "yan")) return;

        try
        {
            var userno = _setting.UserName;
            var password = _setting.Password;
            var code = _setting.Code; // 验证码

            if (!string.IsNullOrEmpty(userno) && !string.IsNullOrEmpty(password))
            {
                var para = new Dictionary<string, string>
                {
                    { "user", userno },
                    { "pass", password }
                };
                if (!string.IsNullOrEmpty(code))
                {
                    para.Add("code", code);
                }

                WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/login", para, null,
                    new MemoryStream(), new CancellableProgress(), delegate(byte[] result)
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
                                }
                                else
                                {
                                    Console.WriteLine("身份验证失败，已终止程序");
                                    Console.ReadKey();
                                    System.Environment.Exit(0);
                                }
                            }
                            else
                            {
                                string msg = json["msg"].ToString();
                                Console.WriteLine(msg + "，已终止程序");
                                Console.ReadKey();
                                System.Environment.Exit(0);
                            }
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine("接口处理异常，已终止程序：" + e.Message);
                            Console.ReadKey();
                            System.Environment.Exit(0);
                        }
                    }, delegate(Exception e)
                    {
                        Console.WriteLine("登录验证异常，已终止程序");
                        Console.ReadKey();
                        System.Environment.Exit(0);
                    });
            }
            else
            {
                Console.WriteLine("登录信息文件格式错误，缺少用户名或密码");
                Console.ReadKey();
                System.Environment.Exit(0);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine("读取登录信息文件时出错：" + e.Message);
            Console.ReadKey();
            System.Environment.Exit(0);
        }
    }

    /// <summary>
    /// 写入在线访问 Token
    /// </summary>
    public static void WriteOnlineAccessToken()
    {
        if (ScreensManager.CurrentScreen is PlayScreen)
        {
            SettingsManager.OnlineAccessToken = ModsManager.GetMd5(GetMachineID.GetMachineGuid() + "yan");
            SettingsManager.SaveSettings();
            ScreensManager.OnEnterScreen -= WriteOnlineAccessToken;
        }
    }

    /// <summary>
    /// 获取游戏配置
    /// </summary>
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

    /// <summary>
    /// 创建新的存档
    /// </summary>
    private static WorldInfo CreateNewWorld()
    {
        var worldSetting = new WorldSettings
        {
            OriginalSerializationVersion = VersionsManager.SerializationVersion,
            RunServer = true,
            Name = string.IsNullOrEmpty(_setting.WorldName)
                ? WorldsManager.NewWorldNames[Random.Shared.Next(0, WorldsManager.NewWorldNames.Count - 1)]
                : _setting.WorldName,
            Seed = _setting.WorldSeed,
            IsNeedCommunityLogin = _setting.WorldNeedLogin,
            Password = _setting.WorldPassword,
            KeywordBlocking = _setting.WorldKeywordBlocking,
            RandomSpawnPosition = _setting.RandomSpawnPosition,
            MaxOnlinePlayerCount = _setting.WorldMaxPlayers,
            DaySpeed = _setting.WorldDaySpeed,
            RecoverFator = _setting.WorldRecoverySpeed,
            DisableBlocks = _setting.WorldDisableBlocks,
            GameMode = _setting.GameMode,
        };

        var worldInfo = WorldsManager.CreateWorld(worldSetting, _setting.WorldPath);
        return worldInfo;
    }

    /// <summary>
    /// 更新存档
    /// </summary>
    private static void UpdateWorld(WorldInfo originInfo)
    {
        if (originInfo.WorldSettings.Seed != _setting.WorldSeed ||
            originInfo.WorldSettings.Name != _setting.WorldName)
        {
            term.Log(LogType.Warning, "存档的 Seed 和 Name 在存档创建完成之后不可修改");
        }

        var worldSetting = new WorldSettings
        {
            OriginalSerializationVersion = VersionsManager.SerializationVersion,
            RunServer = true,
            Name = originInfo.WorldSettings.Name,
            Seed = originInfo.WorldSettings.Seed,
            IsNeedCommunityLogin = _setting.WorldNeedLogin,
            Password = _setting.WorldPassword,
            KeywordBlocking = _setting.WorldKeywordBlocking,
            RandomSpawnPosition = _setting.RandomSpawnPosition,
            MaxOnlinePlayerCount = _setting.WorldMaxPlayers,
            DaySpeed = _setting.WorldDaySpeed,
            RecoverFator = _setting.WorldRecoverySpeed,
            DisableBlocks = _setting.WorldDisableBlocks,
            GameMode = _setting.GameMode,
        };

        WorldsManager.ChangeWorld(_setting.WorldPath, worldSetting);
    }
}
