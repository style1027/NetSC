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

namespace Game
{
	public class NetPlayScreen : Screen
	{
		public ListPanelWidget m_worldsListWidget;
		public static string fName = "NetPlayScreen";
		public enum ConnectState
		{
			Unavaliable,
			Checking,
			Avaliable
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
            public bool fromLocal;
            public bool fromCommunity;
            public override int GetHashCode() => ip.GetHashCode();

			public override bool Equals(object obj)
			{
				var connect = (Connect)obj;
				return connect != null && connect.ip == ip; //为什么还要判断模式 && connect.gameMode == gameMode;
			}

			public override string ToString()
			{
				return $"{name} | {ip}";
			}
		}

		public static Dictionary<string, string> IpToDNS = new Dictionary<string, string>();

        public static Dictionary<string, string> DNSToName = new Dictionary<string, string>();

        BevelledButtonWidget FilterBtn;

        List<Thread> runningTasks = new List<Thread>();

		bool lookingForServer;

        int FilterType;

        public NetPlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<ButtonWidget>("NewWorld").Text = "删除服务器";
            var btn = Children.Find<ButtonWidget>("Play");
            btn.Text = "添加服务器";
            FilterBtn = new BevelledButtonWidget() { Style = ContentManager.Get<XElement>("Styles/ButtonStyle_160x60"), Text = "全部" };
            btn.ParentWidget.AddChildren(FilterBtn);
            Children.Find<ButtonWidget>("Properties").Text = "刷新列表";
			m_worldsListWidget.ItemWidgetFactory += (obj) =>
			{
				var connect = (Connect)obj;
				var stackPanelWidget = new StackPanelWidget() { Direction = LayoutDirection.Vertical };
				var labelWidget = new LabelWidget
				{
					Name = "line1"
				};
				var labelWidget2 = new LabelWidget
				{
					Name = "line2"
				};
				string needLogin = connect.IsNeedLoginCommunity ? " | 需要登录社区" : "";
                string timeOfDay = $" | {SubsystemTimeOfDay.GetTimeOfDayText(connect.TimeOfDay)}";
				string validTime = !string.IsNullOrEmpty(connect.ValidTime) ? $" | 展示到期时间:{connect.ValidTime}" : "";
                switch (connect.state)
				{
					case ConnectState.Avaliable:
						labelWidget.Text = $"{connect} ({(connect.usedTime / 2):0} ms)";
						labelWidget.Color = Color.LightGreen;
						labelWidget2.Text = $"{connect.version} | 玩家{connect.playerCount}/{connect.maxCount} | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}{timeOfDay}{needLogin}{validTime}";
						break;
					case ConnectState.Checking:
						labelWidget.Text = $"{connect} （检查连接中...）";
						labelWidget.Color = Color.White;
						break;
					case ConnectState.Unavaliable:
						labelWidget.Text = $"{connect} （失败）";
						labelWidget.Color = Color.LightRed;
						break;
				}
				stackPanelWidget.Children.Add(labelWidget);
				stackPanelWidget.Children.Add(labelWidget2);
				return stackPanelWidget;
			};
			m_worldsListWidget.ScrollPosition = 0f;
			m_worldsListWidget.ScrollSpeed = 0f;
			m_worldsListWidget.ItemClicked += OnItemClick;
            Program.HandleUri += (uri) => {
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
                        Time.QueueTimeDelayedExecution(Time.RealTime + 1, () => {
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
			if(connect != null && !m_worldsListWidget.Items.Contains(connect))
                m_worldsListWidget.AddItem(connect);
        }

        public void RemoveConnectToListWidget(Connect connect)
        {
            if (connect != null && m_worldsListWidget.Items.Contains(connect))
                m_worldsListWidget.RemoveItem(connect);
        }

        public bool CheckConnectExists(Connect connect, out Connect found)
		{
            found = ModsManager.Connects.Find(x => x.Equals(connect));
			return found != null;
		}

		public void OnItemClick(object item)
		{
			if (item is Connect connect && m_worldsListWidget.SelectedItem != null)
			{
				if (connect.IsNeedLoginCommunity && string.IsNullOrEmpty(SettingsManager.CommunityAccessUser))
				{
                    DialogsManager.Confirm("请登录社区后再进行操作", btn => {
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
							if (string.IsNullOrEmpty(pwd) == false) ConnectTo(connect, pwd);
							else DialogsManager.HideAllDialogs();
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
            if (!CheckConnectExists(connect, out Connect found))
            {
                found = connect;
                ModsManager.AddConnect(found);
            }
            else
            {
                found.savedPassword = passwd;
                found.name = connect.name;
                found.ip = connect.ip;
            }
            if (CommonLib.Resolve(found.ip, out IPEndPoint ep))
			{
				DialogsManager.HideAllDialogs();
				ScreensManager.SwitchScreen("GameLoading", null, null, ep, passwd);
			}
			else
			{
				DialogsManager.Alert("连接服务器失败");
			}
		}

		public void UpdateList()
		{
			var selected = (Connect)m_worldsListWidget.SelectedItem;
			if(m_worldsListWidget.Items.Count > 0)
			{
                m_worldsListWidget.ClearItems();
            }
			ModsManager.Connects.Sort((c1, c2) =>
			{
				return (int)c2.state - (int)c1.state;
			});
            for (int i = 0; i < ModsManager.Connects.Count; i++)
            {
                var flag = FilterType == 0;
                flag |= ModsManager.Connects[i].fromCommunity && FilterType == 1;
                flag |= ModsManager.Connects[i].fromLocal && FilterType == 2;
                flag |= ModsManager.Connects[i].fromBroadcast && FilterType == 3;
                if (flag) AddConnectToListWidget(ModsManager.Connects[i]);
            }
            m_worldsListWidget.SelectedItem = selected;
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
                while (s.ElapsedMilliseconds < 5000 && !received)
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
                    while (s.ElapsedMilliseconds < 5000 && !received)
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
            lookingForServer = true;
            if (FilterType == 1 || FilterType == 0)
            {//从服务器
                WebManager.Get(SchubExternalContentProvider.m_redirectUri + "/com/serverlist?version=" + ProjectNet.Server_Version, null, null, new CancellableProgress(), (data) =>
                {
                    var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
                    ServerList connects = ModsManager.DeserializeJson<ServerList>(streamReader.ReadToEnd());
                    foreach (Connect c in connects.list)
                    {
                        DNSToName[c.ip] = c.name;
                        if (!CheckConnectExists(c, out Connect found))
                        {
                            found = c;
                            found.fromCommunity = true;
                            found.state = ConnectState.Checking;
                            ModsManager.AddConnect(found);
                            AddIntoCheckList(found);
                        }
                        else
                        {
                            found.fromCommunity = true;
                            found.ValidTime = c.ValidTime;
                            found.name = c.name;
                        }
                    }
                    UpdateList();
                }, (exp) => { });
            }
            if (FilterType == 2 || FilterType == 0)
            { //从本地
                int count = ModsManager.Connects.Count;
                for (int i = 0; i < count; i++)
                {
                    if (i < ModsManager.Connects.Count)
                    {
                        Connect c = ModsManager.Connects[i];
                        c.state = ConnectState.Checking;
                        c.fromLocal = true;
                        AddIntoCheckList(c);
                    }
                }
                UpdateList();
            }
            if (FilterType == 3 || FilterType == 0)
            {//从局域网
                var thread = new Thread(() => DiscoverLocalServers(delegate
                {
                    lookingForServer = false;
                }))
                { IsBackground = true };
                thread.Start();
                runningTasks.Add(thread);
            }
        }
        public override void Enter(object[] parameters)
		{
            RefreshConnects();
		}
        public override void Leave()
        {
            runningTasks.Clear();
            //ModsManager.Connects与界面列表同步，防止多线程快速刷新导致Connects数量持续增加
            ModsManager.Connects.Clear();
			for (int i = 0; i < m_worldsListWidget.Items.Count; i++)
            {
                Connect c = (Connect)m_worldsListWidget.Items[i];
				if(c != null)
				{
					ModsManager.AddConnect(c);
                }
            }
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
                Children.Find<ButtonWidget>("NewWorld").IsEnabled = m_worldsListWidget.SelectedItem != null;
                if (Children.Find<ButtonWidget>("NewWorld").IsClicked) //删除服务器
                {
                    if (m_worldsListWidget.SelectedItem != null)
                    {
                        Connect c = (Connect)m_worldsListWidget.SelectedItem;
                        ModsManager.RemoveConnect(c);
						RemoveConnectToListWidget(c);
                    }
                }
                if (Children.Find<ButtonWidget>("Properties").IsClicked) //刷新
                {
                    RefreshConnects();
                }
                Children.Find<LabelWidget>("TopBar.Label").Text = "服务器列表(" + ModsManager.Connects.Count + ")" + (lookingForServer ? "[寻找本地游戏中...]" : "");
                if (Children.Find<ButtonWidget>("Play").IsClicked) //添加服务器
                {
                    DialogsManager.ShowDialog(null, new AddServerDialog((name, ip) =>
                    {
                        var connect = new Connect
                        {
                            name = name,
                            ip = ip
                        };
                        ModsManager.AddConnect(connect);
                        AddIntoCheckList(connect);
                        UpdateList();
                    }));
                }
                if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
                {
                    ScreensManager.SwitchScreen("MainMenu");
                    m_worldsListWidget.SelectedItem = null;
                }
            }
			catch(Exception e)
			{
				Log.Warning(e.Message);
			}
            if (FilterBtn.IsClicked)
            {
                switch (FilterType)
                {
                    case 0:
                        FilterType = 1;
                        FilterBtn.Text = "从服务器";
                        break;
                    case 1:
                        FilterType = 2;
                        FilterBtn.Text = "从本地";
                        break;
                    case 2:
                        FilterType = 3;
                        FilterBtn.Text = "从局域网";
                        break;
                    case 3:
                        FilterType = 0;
                        FilterBtn.Text = "全部";
                        break;
                }
                RefreshConnects();
            }
        }
    }
}
