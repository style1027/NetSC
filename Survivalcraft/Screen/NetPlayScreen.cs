using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Diagnostics;
using System.Net;
using LiteNetLib;
using Game.NetWork.Packages;
using Game.NetWork.ModFileService;

namespace Game
{
    public class NetPlayScreen : Screen
    {
        public enum ConnectState
        {
            Unavaliable,
            Checking,
            Avaliable
        }

        public enum FilterType
        {
            Collect,
            Local,
            Community,
            CommunityOther
        }

        public class ServerList
        {
            public List<Connect> list;
        }

        public class Connect
        {
            public string name;
            public string ip;
            public string version;
            public ushort playerCount;
            public ConnectState state;
            public float TimeOfDay;
            public string ValidTime;
            public long usedTime;
            public GameMode gameMode;
            public bool HasPassword;
            public ushort maxCount;
            public bool IsNeedLoginCommunity;
            public string savedPassword = string.Empty;
            public bool fromBroadcast;
            public bool fromCollect;
            public bool fromLocal;
            public bool fromCommunity;
            public bool fromCommunityOther;
            public Int64 level;
            public string modServerAddress;
            public Season season; // 添加季节属性
            public float timeOfSeason; // 季节进度

            public override int GetHashCode() => ip.GetHashCode();
            public override bool Equals(object obj)
            {
                var connect = (Connect)obj;
                return connect != null && connect.ip == ip; //为什么还要判断模式 && connect.gameMode == gameMode;
            }
            public override string ToString()
            {
                return $"{name}"; //不显示ip了
            }
        }

        public static string fName = "NetPlayScreen";

        public ListPanelWidget m_worldsListWidget;

        public static Dictionary<string, string> IpToDNS = new Dictionary<string, string>();

        public static Dictionary<string, string> DNSToName = new Dictionary<string, string>();

        public List<Thread> runningTasks = new List<Thread>();

        public bool lookingForServer;

        public FilterType m_filterType; //0收藏，1本地，2社区服，3其他服

        //public ButtonWidget m_filterButton;

        public ButtonWidget m_filter0Button;

        public ButtonWidget m_filter1Button;

        public ButtonWidget m_filter2Button;

        public ButtonWidget m_filter3Button;

        public ButtonWidget m_collectButton;

        public ButtonWidget m_addButton;

        public ButtonWidget m_removeButton;

        public ButtonWidget m_refreshButton;

        public LabelWidget m_topBarLabel;

        public float m_refreshTime = 0;

        public bool m_isLoadingList = false;
        //获取季节
        private string GetSeasonText(Season season, float timeOfSeason)
        {
            string seasonName;
            switch (season)
            {
                case Season.Summer:
                    seasonName = timeOfSeason < 0.33f ? "立夏" : (timeOfSeason < 0.67f ? "盛夏" : "末夏");
                    break;
                case Season.Autumn:
                    seasonName = timeOfSeason < 0.33f ? "初秋" : (timeOfSeason < 0.67f ? "桂秋" : "深秋");
                    break;
                case Season.Winter:
                    seasonName = timeOfSeason < 0.33f ? "开冬" : (timeOfSeason < 0.67f ? "仲冬" : "腊冬");
                    break;
                case Season.Spring:
                    seasonName = timeOfSeason < 0.33f ? "新春" : (timeOfSeason < 0.67f ? "春半" : "暮春");
                    break;
                default:
                    seasonName = "未知";
                    break;
            }

            // 添加日志
            Log.Debug($"获取季节文本 - 季节: {season}, 季节进度: {timeOfSeason}, 季节名称: {seasonName}");

            return LanguageControl.Get("SubsystemSeasons", seasonName);
        }
        public NetPlayScreen()
        {
            XElement node = ContentManager.Get<XElement>("Screens/NetPlayScreen");
            LoadContents(this, node);
            m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
            m_filter0Button = Children.Find<ButtonWidget>("TabPage");
            m_filter0Button.Text = LanguageControl.Get("NetPlayScreen", 1);
            m_filter0Button.Size = new Vector2(200, 60);
            m_filter1Button = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") };
            m_filter1Button.Text = LanguageControl.Get("NetPlayScreen", 2);
            m_filter1Button.Size = new Vector2(200, 60);
            m_filter0Button.ParentWidget.AddChildren(m_filter1Button);
            m_filter2Button = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") };
            m_filter2Button.Text = LanguageControl.Get("NetPlayScreen", 3);
            m_filter2Button.Size = new Vector2(200, 60);
            m_filter0Button.ParentWidget.AddChildren(m_filter2Button);
            m_filter3Button = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") };
            m_filter3Button.Text = LanguageControl.Get("NetPlayScreen", 4);
            m_filter3Button.Size = new Vector2(200, 60);
            m_filter0Button.ParentWidget.AddChildren(m_filter3Button);
            m_addButton = Children.Find<ButtonWidget>("Play");
            m_addButton.Text = LanguageControl.Get("NetPlayScreen", 7);
            m_addButton.Size = new Vector2(220, 60);
            m_removeButton = Children.Find<ButtonWidget>("NewWorld");
            m_removeButton.Text = LanguageControl.Get("NetPlayScreen", 8);
            m_removeButton.Size = new Vector2(220, 60);
            m_collectButton = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") };
            m_collectButton.Text = LanguageControl.Get("NetPlayScreen", 9);
            m_collectButton.Size = new Vector2(160, 60);
            m_addButton.ParentWidget.AddChildren(m_collectButton);
            //m_filterButton = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") };
            //m_filterButton.Text = "更多";
            //m_filterButton.Size = new Vector2(160, 60);
            //m_addButton.ParentWidget.AddChildren(m_filterButton);
            m_refreshButton = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60") }; ;
            m_refreshButton.Text = LanguageControl.Get("NetPlayScreen", 10);
            m_refreshButton.Size = new Vector2(160, 60);
            m_addButton.ParentWidget.RemoveChildren(Children.Find<ButtonWidget>("Properties"));
            m_addButton.ParentWidget.AddChildren(m_refreshButton);
            m_topBarLabel = Children.Find<LabelWidget>("TopBar.Label");
            m_worldsListWidget.ItemWidgetFactory += (obj) =>
            {
                var connect = (Connect)obj;
                var stackPanelWidget = new StackPanelWidget() { Direction = LayoutDirection.Vertical };
                var labelWidget = new LabelWidget { Name = "line1" };
                var labelWidget2 = new LabelWidget { Name = "line2" };

                string needLogin = connect.IsNeedLoginCommunity ? " | " + LanguageControl.Get("NetPlayScreen", 16) : "";
                string timeOfDay = $" | {SubsystemTimeOfDay.GetTimeOfDayText(connect.TimeOfDay)}";
                string validTime = !string.IsNullOrEmpty(connect.ValidTime) ? $" | 展示到期时间:{connect.ValidTime}" : "";
                // 获取季节文本
                string seasonText = GetSeasonText(connect.season, connect.timeOfSeason); // 调用 GetSeasonText 方法
                Log.Debug($"添加服务器到列表 - 版本: {connect.version}, 玩家数: {connect.playerCount}/{connect.maxCount}, 游戏模式: {connect.gameMode}, 时间: {timeOfDay}, 季节: {seasonText}, 需要登录: {needLogin}, 展示到期时间: {validTime}");

                switch (connect.state)
                {
                    case ConnectState.Avaliable:
                        {
                            labelWidget.Text = $"{connect} ({(connect.usedTime / 2):0} ms)";
                            labelWidget.Color = Color.LightGreen;                           
                            labelWidget2.Text = $"{connect.version} | {LanguageControl.Get("NetPlayScreen", 13)} {connect.playerCount}/{connect.maxCount} | {LanguageControl.Get("NetPlayScreen", 14)}: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}{timeOfDay} | {LanguageControl.Get("NetPlayScreen", 13)}: {seasonText}{needLogin}{validTime}";
                            break;
                        }
                    case ConnectState.Checking:
                        {
                            labelWidget.Text = $"{connect} （检查连接中...）";
                            labelWidget.Color = Color.White;
                            break;
                        }
                    case ConnectState.Unavaliable:
                        {
                            labelWidget.Text = $"{connect} {LanguageControl.Get("NetPlayScreen", 15)}";
                            labelWidget.Color = Color.LightRed;
                            break;
                        }
                }
                stackPanelWidget.Children.Add(labelWidget);
                stackPanelWidget.Children.Add(labelWidget2);
                return stackPanelWidget;
            };
            m_worldsListWidget.ScrollPosition = 0f;
            m_worldsListWidget.ScrollSpeed = 0f;
            m_worldsListWidget.ItemClicked += OnItemClick;
            Program.HandleUri += (uri) =>
            {
                if (uri.m_uri.Host == "online")
                {
                    var ip = uri.m_uri.AbsolutePath.Substring(1);
                    Connect connect = new Connect();
                    string[] arr = ip.Split(new char[] { '/' }, StringSplitOptions.None);
                    if (arr.Length > 0)
                    {
                        switch (arr.Length)
                        {
                            case 1:
                                connect.ip = arr[0];
                                connect.savedPassword = string.Empty;
                                connect.name = "scheme_" + DateTime.Now.Ticks;
                                break;
                            case 2:
                                connect.ip = arr[0];
                                connect.savedPassword = arr[1];
                                connect.name = "scheme_" + DateTime.Now.Ticks;
                                break;
                            case 3:
                                connect.ip = arr[0];
                                connect.savedPassword = arr[1];
                                connect.name = arr[2];
                                break;
                        }
                        Time.QueueTimeDelayedExecution(Time.RealTime + 1, () =>
                        {
                            Log.Information($"连接到服务器:{connect.ip}/{connect.savedPassword}");
                            ConnectTo(connect, connect.savedPassword);
                        });
                    }
                    else
                    {
                        DialogsManager.Alert("提示", "不能识别的连接");
                    }
                    uri.IsHandle = true;
                }
            };
        }

        public void AddConnectToListWidget(Connect connect)
        {
            if (connect != null && !m_worldsListWidget.Items.Contains(connect))
            {
                Log.Debug($"客户接收季节: {connect.season}, 季节时间: {connect.timeOfSeason}");
                m_worldsListWidget.AddItem(connect);
            }
        }

        public void RemoveConnectToListWidget(Connect connect)
        {
            if (connect != null && m_worldsListWidget.Items.Contains(connect))
                m_worldsListWidget.RemoveItem(connect);
        }

        //连接是否存在
        public bool CheckConnectExists(Connect connect, out Connect found)
        {
            found = null;
            if (m_filterType == FilterType.Collect)
            {
                found = ModsManager.CollectConnects.Find(x => x.Equals(connect));
            }
            if (m_filterType == FilterType.Local)
            {
                found = ModsManager.SaveConnects.Find(x => x.Equals(connect));
            }
            if (m_filterType == FilterType.Community || m_filterType == FilterType.CommunityOther)
            {
                found = ModsManager.OnlineConnects.Find(x => x.Equals(connect));
            }
            return found != null;
        }

        //本地连接是否存在
        public bool CheckSaveConnectExists(Connect connect, out Connect found)
        {
            found = ModsManager.SaveConnects.Find(x => x.Equals(connect));
            return found != null;
        }

        //收藏连接是否存在
        public bool CheckCollectConnectExists(Connect connect, out Connect found)
        {
            found = ModsManager.CollectConnects.Find(x => x.Equals(connect));
            return found != null;
        }

        //更多服连接是否存在
        public bool CheckOnlineConnectExists(Connect connect, out Connect found)
        {
            found = ModsManager.OnlineConnects.Find(x => x.Equals(connect));
            return found != null;
        }

        public void OnItemClick(object item)
        {
            if (item != null && m_worldsListWidget.SelectedItem == item)
            {
                Connect connect = (Connect)item;
                if (connect.IsNeedLoginCommunity && string.IsNullOrEmpty(SettingsManager.CommunityAccessUser))
                {
                    DialogsManager.Confirm("请登录社区后再进行操作", btn =>
                    {
                        if (btn == MessageDialogButton.Button1)
                        {
                            DialogsManager.ShowDialog(null, new LoginDialog());
                        }
                    });
                }
                else
                {
                    if (connect.HasPassword)
                    {
                        string pwdx = string.Empty;
                        if (CheckConnectExists(connect, out Connect found))
                        {
                            found.savedPassword = connect.savedPassword;
                            pwdx = found.savedPassword;
                        }
                        DialogsManager.ShowDialog(this, new TextBoxDialog("请输入房间密码", pwdx, 16, (pwd) =>
                        {
                            if (!string.IsNullOrEmpty(pwd))
                            {
                                ConnectTo(connect, pwd);
                            }
                            else
                            {
                                DialogsManager.HideAllDialogs();
                            }
                        }));
                    }
                    else
                    {
                        ConnectTo(connect);
                    }
                }
            }
        }

        public void ConnectTo(Connect connect, string passwd = null)
        {
            //如果本地没有，则保存到本地
            if (!CheckSaveConnectExists(connect, out Connect temp))
            {
                ModsManager.SaveConnects.Add(connect);
            }
            if (!CheckConnectExists(connect, out Connect found))
            {
                found = connect;
            }
            else
            {
                found.savedPassword = passwd;
                found.name = connect.name;
                found.ip = connect.ip;
            }
            if (CommonLib.Resolve(found.ip, out IPEndPoint ep))
            {
                if (!String.IsNullOrEmpty(connect.modServerAddress))
                {
                    ModFileClient.DownloadModAndJoinServer(connect.modServerAddress, ep, passwd);
                }
                else
                {
                    DialogsManager.HideAllDialogs();
                    ScreensManager.SwitchScreen("GameLoading", null, null, ep, passwd);
                }
            }
            else
            {
                DialogsManager.Alert("连接服务器失败");
            }
        }

        public void UpdateList()
        {
            try
            {
                m_worldsListWidget.ClearItems();

                if (m_filterType == FilterType.Collect)
                {
                    UpdateCollectList();
                }
                else if (m_filterType == FilterType.Local)
                {
                    UpdateLocalList();
                }
                else if (m_filterType == FilterType.Community || m_filterType == FilterType.CommunityOther)
                {
                    UpdateCommunityList();
                }
            }
            catch (Exception e)
            {
                Log.Error("UpdateNetList:" + e.Message);
            }
        }

        //检查所有的Connect是否可以正常连接
        private bool CheckingConnects(List<Connect> connects)
        {

            foreach (Connect c in connects)
            {
                if (c != null)
                {
                    if (c.state == ConnectState.Checking)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private void UpdateCollectList()
        {
            if (!CheckingConnects(ModsManager.CollectConnects))
            {
                return;
            }
            ModsManager.CollectConnects.Sort((c1, c2) =>
            {
                return (int)c2.state - (int)c1.state;
            });
            for (int i = 0; i < ModsManager.CollectConnects.Count; i++)
            {
                AddConnectToListWidget(ModsManager.CollectConnects[i]);
            }
            m_isLoadingList = false;
        }

        private void UpdateLocalList()
        {
            if (!CheckingConnects(ModsManager.SaveConnects))
            {
                return;
            }
            ModsManager.SaveConnects.Sort((c1, c2) =>
            {
                return (int)c2.state - (int)c1.state;
            });
            for (int i = 0; i < ModsManager.SaveConnects.Count; i++)
            {
                AddConnectToListWidget(ModsManager.SaveConnects[i]);
            }
            m_isLoadingList = false;
        }

        private void UpdateCommunityList()
        {
            if (!CheckingConnects(ModsManager.OnlineConnects))
            {
                return;
            }
            ModsManager.OnlineConnects.Sort((c1, c2) =>
            {
                return (int)c2.state - (int)c1.state;
            });
            for (int i = 0; i < ModsManager.OnlineConnects.Count; i++)
            {
                if (m_filterType == FilterType.Community && ModsManager.OnlineConnects[i].fromCommunity)
                {
                    AddConnectToListWidget(ModsManager.OnlineConnects[i]);
                }
                if (m_filterType == FilterType.CommunityOther && ModsManager.OnlineConnects[i].fromCommunityOther)
                {
                    AddConnectToListWidget(ModsManager.OnlineConnects[i]);
                }
            }
            m_isLoadingList = false;
        }


        /// <summary>
        /// 发现局域网服务器
        /// </summary>
        /// <param name="end"></param>
        private static void DiscoverLocalServers(Action end)
        {
            var listener = new EventBasedNetListener();
            var net = new NetManager(listener) { ReuseAddress = true };
            bool received = false;
            try
            {
                net.UnconnectedMessagesEnabled = true;
                //net.IPv6Enabled = IPv6Mode.Disabled;
                net.Start();
                var s = Stopwatch.StartNew();
                listener.NetworkReceiveUnconnectedEvent += (ep, r, ty) =>
                {
                    if (ep.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return;
                    ServerInfoPackage serverInfoPackage = PackageManager.DecodePackage<ServerInfoPackage>(null, r, null, null, ep);
                    serverInfoPackage.Ping = (int)s.ElapsedMilliseconds;
                    serverInfoPackage.From.IsLocalRemote = true;
                    serverInfoPackage.Handle(null, null, false);
                    received = true;
                };
                NetNode.SendWriterFromPackage(net, new IPackage[] { new ServerInfoPackage(true) }, null);
                while (s.ElapsedMilliseconds < 2000 && !received)
                {
                    net.PollEvents();
                    Thread.Sleep(1);
                }
#if DEBUG
                Log.Information("Exit Discover");
#endif
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
            finally
            {
                net.Stop();
                end?.Invoke();
            }
        }

        private static void CheckConnect(Connect c)
        {
            var listener = new EventBasedNetListener();
            var net = new NetManager(listener) { ReuseAddress = true };
            try
            {
                net.UnconnectedMessagesEnabled = true;
                net.Start();
                bool received = false;
                c.state = ConnectState.Checking;
                if (CommonLib.Resolve(c.ip, out IPEndPoint cep))
                {
                    IpToDNS[cep.Address.ToString() + ":" + cep.Port] = c.ip;
                    var s = Stopwatch.StartNew();
                    listener.NetworkReceiveUnconnectedEvent += (ep, r, ty) =>
                    {
                        if (ep.Address.Equals(cep.Address))
                        {
                            ServerInfoPackage serverInfoPackage = PackageManager.DecodePackage<ServerInfoPackage>(null, r, null, null, ep);
                            serverInfoPackage.Ping = (int)s.ElapsedMilliseconds;
                            serverInfoPackage.Handle(null, null, false);
                            received = true;
                        }
                    };
                    NetNode.SendWriterFromPackage(net, new IPackage[] { new ServerInfoPackage(true) }, cep);
                    while (s.ElapsedMilliseconds < 500 && !received)
                    {
                        net.PollEvents();
                        Thread.Sleep(1);
                    }
#if DEBUG
                    Log.Information("Exit Check Connect");
#endif
                }
                if (c.state == ConnectState.Checking)
                {
                    c.state = ConnectState.Unavaliable;
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                c.state = ConnectState.Unavaliable;
            }
            finally
            {
                net.Stop();
            }
        }

        private void AddIntoCheckList(Connect connect)
        {
            var thread = new Thread(() => CheckConnect(connect)) { IsBackground = true };
            thread.Start();
            runningTasks.Add(thread);
        }

        private void RefreshConnects()
        {
            runningTasks.Clear();
            m_worldsListWidget.ClearItems();
            if (m_filterType == FilterType.Collect) //收藏
            {
                int count = ModsManager.CollectConnects.Count;
                for (int i = 0; i < count; i++)
                {
                    if (i < ModsManager.CollectConnects.Count)
                    {
                        Connect c = ModsManager.CollectConnects[i];
                        c.state = ConnectState.Checking;
                        c.fromCollect = true;
                        AddIntoCheckList(c);
                    }
                }
                UpdateList();
            }
            if (m_filterType == FilterType.Local) //本地
            {
                lookingForServer = true;
                var thread = new Thread(() => DiscoverLocalServers(delegate
                {
                    lookingForServer = false;
                }))
                { IsBackground = true };
                thread.Start();
                runningTasks.Add(thread);

                int count = ModsManager.SaveConnects.Count;
                for (int i = 0; i < count; i++)
                {
                    if (i < ModsManager.SaveConnects.Count)
                    {
                        Connect c = ModsManager.SaveConnects[i];
                        c.state = ConnectState.Checking;
                        c.fromLocal = true;
                        AddIntoCheckList(c);
                    }
                }
                UpdateList();
            }
            if (m_filterType == FilterType.Community || m_filterType == FilterType.CommunityOther) //社区服&其他服
            {
                ModsManager.OnlineConnects.Clear();
                LoadExternalServerList(SchubExternalContentProvider.m_redirectUri + "/com/serverlist?version=" + ProjectNet.Server_Version);
                LoadExternalServerList("http://schelper.trk34.top:34340" + "/com/serverlist?version=" + ProjectNet.Server_Version);
            }
        }

        public void LoadExternalServerList(string url)
        {
            WebManager.Get(url, null, null, new CancellableProgress(), (data) =>
            {
                var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
                ServerList connects = ModsManager.DeserializeJson<ServerList>(streamReader.ReadToEnd());
                ProcessConnectList(connects);
            }, (exp) => { });
        }

        public void ProcessConnectList(ServerList connects)
        {
            foreach (Connect c in connects.list)
            {
                DNSToName[c.ip] = c.name;
                if (!CheckOnlineConnectExists(c, out Connect found))
                {
                    found = c;
                    found.fromCommunity = (c.level == 1);
                    found.fromCommunityOther = (c.level == 0);
                    found.state = ConnectState.Checking;
                    ModsManager.OnlineConnects.Add(found);
                    AddIntoCheckList(found);
                }
                else
                {
                    found.name = c.name;
                    found.fromCommunity = (c.level == 1);
                    found.fromCommunityOther = (c.level == 0);
                    found.state = ConnectState.Checking;
                    found.ValidTime = c.ValidTime;
                    AddIntoCheckList(found);
                }
            }
            UpdateList();
        }

        public override void Enter(object[] parameters)
        {
            m_filterType = FilterType.Community;
            //m_filterButton.Text = "自定义";
            RefreshConnects();
        }

        public override void Leave()
        {
            runningTasks.Clear();
        }

        public override void Update()
        {
            try
            {
                for (int i = runningTasks.Count - 1; i >= 0; i--)
                {
                    if (runningTasks[i].ThreadState == System.Threading.ThreadState.Stopped)
                    {
                        runningTasks.RemoveAt(i);
                        UpdateList();
                        break;
                    }
                }
                m_addButton.IsEnabled = (m_filterType == FilterType.Collect || m_filterType == FilterType.Local);
                m_removeButton.IsEnabled = (m_worldsListWidget.SelectedItem != null && (m_filterType == FilterType.Collect || m_filterType == FilterType.Local));
                //int connectCount = m_filterType == FilterType.Collect ? ModsManager.CollectConnects.Count : (m_filterType == FilterType.Local ? ModsManager.SaveConnects.Count : ModsManager.OnlineConnects.Count);
                m_topBarLabel.Text = LanguageControl.Get("NetPlayScreen", 5) + "(" + m_worldsListWidget.Items.Count + ")" + (lookingForServer ? LanguageControl.Get("NetPlayScreen", 6) : "");
                if (Time.PeriodicEvent(0.1f, 0))
                {
                    m_refreshTime += 0.1f;
                }
                m_refreshButton.IsEnabled = m_refreshTime > 1f;
                m_refreshButton.Color = m_refreshButton.IsEnabled ? Color.Green : Color.LightGray;
                m_filter0Button.Color = (m_filterType == FilterType.Community) ? Color.Green : Color.White;
                m_filter1Button.Color = (m_filterType == FilterType.CommunityOther) ? Color.Green : Color.White;
                m_filter2Button.Color = (m_filterType == FilterType.Collect) ? Color.Green : Color.White;
                m_filter3Button.Color = (m_filterType == FilterType.Local) ? Color.Green : Color.White;

                string loadingText = LanguageControl.Get("NetPlayScreen", 17);
                m_filter0Button.Text = (m_filterType == FilterType.Community) ? loadingText : LanguageControl.Get("NetPlayScreen", 1);
                m_filter1Button.Text = (m_filterType == FilterType.CommunityOther) ? loadingText : LanguageControl.Get("NetPlayScreen", 2);
                m_filter2Button.Text = (m_filterType == FilterType.Collect) ? loadingText : LanguageControl.Get("NetPlayScreen", 3);
                m_filter3Button.Text = (m_filterType == FilterType.Local) ? loadingText : LanguageControl.Get("NetPlayScreen", 4);

                if (!m_isLoadingList)
                {
                    m_filter0Button.Text = (m_filterType == FilterType.Community) ? LanguageControl.Get("NetPlayScreen", 1) : m_filter0Button.Text;
                    m_filter1Button.Text = (m_filterType == FilterType.CommunityOther) ? LanguageControl.Get("NetPlayScreen", 2) : m_filter1Button.Text;
                    m_filter2Button.Text = (m_filterType == FilterType.Collect) ? LanguageControl.Get("NetPlayScreen", 3) : m_filter2Button.Text;
                    m_filter3Button.Text = (m_filterType == FilterType.Local) ? LanguageControl.Get("NetPlayScreen", 4) : m_filter3Button.Text;
                }
                if (m_addButton.IsClicked) //添加服务器
                {
                    DialogsManager.ShowDialog(null, new AddServerDialog((name, ip) =>
                    {
                        var connect = new Connect
                        {
                            name = name,
                            ip = ip
                        };
                        if (m_filterType == FilterType.Collect)
                        {
                            if (CheckCollectConnectExists(connect, out Connect found))
                            {
                                ModsManager.CollectConnects.Remove(found);
                            }
                            ModsManager.CollectConnects.Add(connect);
                        }
                        else
                        {
                            if (CheckSaveConnectExists(connect, out Connect found))
                            {
                                ModsManager.SaveConnects.Remove(found);
                            }
                            ModsManager.SaveConnects.Add(connect);
                        }
                        AddIntoCheckList(connect);
                        UpdateList();
                    }));
                }
                if (m_removeButton.IsClicked) //删除服务器
                {
                    if (m_worldsListWidget.SelectedItem != null)
                    {
                        Connect c = (Connect)m_worldsListWidget.SelectedItem;
                        if (m_filterType == FilterType.Collect && CheckCollectConnectExists(c, out Connect found))
                        {
                            ModsManager.CollectConnects.Remove(found);
                        }
                        if (m_filterType == FilterType.Local && CheckSaveConnectExists(c, out Connect found2))
                        {
                            ModsManager.SaveConnects.Remove(found2);
                        }
                        UpdateList();
                    }
                }
                if (m_collectButton.IsClicked)
                {
                    if (m_worldsListWidget.SelectedItem != null && m_filterType != FilterType.Collect)
                    {
                        Connect c = (Connect)m_worldsListWidget.SelectedItem;
                        if (CheckCollectConnectExists(c, out Connect found))
                        {
                            ModsManager.CollectConnects.Remove(found);
                        }
                        ModsManager.CollectConnects.Add(c);
                        DialogsManager.ShowDialog(this, new MessageDialog(LanguageControl.Get("NetPlayScreen", 11), $"[{c.name}]" + LanguageControl.Get("NetPlayScreen", 12), LanguageControl.Get("Usual", "ok"), null, null));
                    }
                }
                if (m_refreshButton.IsClicked && m_refreshTime > 1f) //刷新
                {
                    m_isLoadingList = true;
                    m_refreshTime = 0;
                    RefreshConnects();
                }
                if (m_filter0Button.IsClicked && m_filterType != FilterType.Community) //社区服
                {
                    m_isLoadingList = true;
                    m_filterType = FilterType.Community;
                    RefreshConnects();
                }
                if (m_filter1Button.IsClicked && m_filterType != FilterType.CommunityOther) //个人服
                {
                    m_isLoadingList = true;
                    m_filterType = FilterType.CommunityOther;
                    RefreshConnects();
                }
                if (m_filter2Button.IsClicked && m_filterType != FilterType.Collect) //收藏
                {
                    m_isLoadingList = true;
                    m_filterType = FilterType.Collect;
                    RefreshConnects();
                }
                if (m_filter3Button.IsClicked && m_filterType != FilterType.Local) //本地
                {
                    m_isLoadingList = true;
                    m_filterType = FilterType.Local;
                    RefreshConnects();
                }
                if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
                {
                    ScreensManager.SwitchScreen("MainMenu");
                    m_worldsListWidget.SelectedItem = null;
                }
            }
            catch (Exception e)
            {
                Log.Warning(e.Message);
            }
        }
    }
}
