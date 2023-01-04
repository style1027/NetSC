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
			public long ValidTime;
			public long usedTime;
			public GameMode gameMode;
			public bool HasPassword;
			public ushort maxCount;
			public bool IsNeedLoginCommunity;
			public string savedPassword = string.Empty;
			public override int GetHashCode() => ip.GetHashCode();

			public override bool Equals(object obj)
			{
				var connect = (Connect)obj;
				return connect != null && connect.ip == ip;
			}

			public override string ToString()
			{
				return $"{name} | {ip}";
			}
		}
		List<Thread> runningTasks = new List<Thread>();

		bool lookingForServer;

		List<Connect> localConnects = new List<Connect>();

		public NetPlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<ButtonWidget>("NewWorld").Text = "删除服务器";
			Children.Find<ButtonWidget>("Play").Text = "添加服务器";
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
				switch (connect.state)
				{
					case ConnectState.Avaliable:
						labelWidget.Text = $"{connect} ({(connect.usedTime / 2):0} ms)";
						labelWidget.Color = Color.LightGreen;
						labelWidget2.Text = $"{connect.version} | 玩家{connect.playerCount}/{connect.maxCount} | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}{timeOfDay}{needLogin}";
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
		}

		public bool CheckConnectExists(Connect connect, out Connect found)
		{
			found = ModsManager.Connects.Find(x => x.ip == connect.ip && x.gameMode == connect.gameMode);
			if (found == null) found = localConnects.Find(x => x.ip == connect.ip && x.gameMode == connect.gameMode);
			return found != null;
		}

		public void OnItemClick(object item)
		{
			if (item is Connect connect && m_worldsListWidget.SelectedItem != null)
			{
				CommonLib.IsOfflineMode = string.IsNullOrEmpty(SettingsManager.CommunityAccessToken);
				if (CommonLib.IsOfflineMode && connect.IsNeedLoginCommunity)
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
				ModsManager.Connects.Add(connect);
			}
			if (CommonLib.Resolve(connect.ip, out IPEndPoint ep))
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
			m_worldsListWidget.ClearItems();
			var list = new List<Connect>(localConnects);
			list.AddRange(ModsManager.Connects);
			list.Sort((c1, c2) =>
			{
				return (int)c2.state - (int)c1.state;
			});
			foreach (Connect connect in list)
			{
				m_worldsListWidget.AddItem(connect);
			}
			m_worldsListWidget.SelectedItem = selected;
		}

		private static void DiscoverLocalServers(Action<Connect> found, Action end)
		{
			var listener = new EventBasedNetListener();
			var net = new NetManager(listener);
			Action update = net.PollEvents;

			try
			{
				net.UnconnectedMessagesEnabled = true;
				//net.IPv6Enabled = IPv6Mode.Disabled;
				net.Start();
				Window.Frame += update;

				var s = Stopwatch.StartNew();
				listener.NetworkReceiveUnconnectedEvent += (ep, r, ty) =>
				{
					if (ep.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return;
					var c = new Connect();
					Package p = new Package(null, r);
					CommonLib.ReadServerInfo(c, p.Reader, s, ep, true);
					found(c);
				};

				while (s.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
				{
					net.SendBroadcast(new Package(null, PackageFlag.DiscoveryRequest).Writer, SettingsManager.BroadcastPort);
					Thread.Sleep(500);
				}
			}
			catch (Exception e)
			{
				Log.Error(e);
			}
			finally
			{
				net.Stop();
				Window.Frame -= update;
				end?.Invoke();
			}
		}

		private static object lockSync = new object();

		private static void CheckConnect(Connect c)
		{
            lock (lockSync)
            {
                var listener = new EventBasedNetListener();
                var net = new NetManager(listener);
                Action update = net.PollEvents;
                try
                {
                    net.UnconnectedMessagesEnabled = true;
                    net.Start();
                    Window.Frame += update;
                    c.state = ConnectState.Checking;
                    if (CommonLib.Resolve(c.ip, out IPEndPoint cep))
                    {
                        var s = Stopwatch.StartNew();
                        listener.NetworkReceiveUnconnectedEvent += (ep, r, ty) =>
                        {
                            if (ep.Address.Equals(cep.Address))
                            {
                                Package p = new Package(null, r);
                                CommonLib.ReadServerInfo(c, p.Reader, s, ep);
                            }
                        };
                        while (s.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT && c.state == ConnectState.Checking)
                        {
                            net.SendUnconnectedMessage(new Package(null, PackageFlag.ServerInfoRequest).Writer, cep);
                            Thread.Sleep(500);
                        }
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
                    Window.Frame -= update;
                }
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
			foreach (Connect c in ModsManager.Connects)
			{
				c.state = ConnectState.Checking;
				AddIntoCheckList(c);
			}
			localConnects.Clear();
			lookingForServer = true;
			WebManager.Get(SPMBoxExternalContentProvider.m_redirectUri + "/com/serverlist?version=" + ProjectNet.Server_Version, null, null, new CancellableProgress(), (data) => {
				var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
				ServerList connects = ModsManager.DeserializeJson<ServerList>(streamReader.ReadToEnd());
                foreach (Connect c in connects.list)
                {
                    if (!CheckConnectExists(c, out Connect found))
                    {
                        c.state = ConnectState.Checking;
                        localConnects.Add(c);
                        AddIntoCheckList(c);
                    }
                }
                UpdateList();
			}, (exp) => { });
			Task.Run(() => DiscoverLocalServers(c =>
			{
				if (!CheckConnectExists(c, out Connect found))
				{
					localConnects.Add(c);
					UpdateList();
				}
			}, delegate
			{
				lookingForServer = false;
			}));
			UpdateList();
		}
		public override void Enter(object[] parameters)
		{
			RefreshConnects();
		}
        public override void Leave()
        {
            for (int i = 0; i < runningTasks.Count; i++)
            {
                try
                {
                    runningTasks[i].Abort();
                }
                catch
                {

                }
            }
            runningTasks.Clear();
        }
        public override void Update()
		{
			for (int i = runningTasks.Count - 1; i >= 0; i--)
			{
				if (runningTasks[i].ThreadState==System.Threading.ThreadState.Stopped)
				{
					runningTasks.RemoveAt(i);
					UpdateList();
					break;
				}
			}
			Children.Find<ButtonWidget>("NewWorld").IsEnabled = m_worldsListWidget.SelectedItem != null;
			if (Children.Find<ButtonWidget>("NewWorld").IsClicked)
			{
				if (m_worldsListWidget.SelectedItem != null)
				{
					ModsManager.Connects.Remove((Connect)m_worldsListWidget.SelectedItem);
					m_worldsListWidget.RemoveItem(m_worldsListWidget.SelectedItem);
				}
			}
			if (Children.Find<ButtonWidget>("Properties").IsClicked)
			{
				foreach (Connect c in ModsManager.Connects)
				{
					c.state = ConnectState.Checking;
				}
				RefreshConnects();
			}
			Children.Find<LabelWidget>("TopBar.Label").Text = "服务器列表(" + ModsManager.Connects.Count + ")" + (lookingForServer ? "[寻找本地游戏中...]" : "");
			if (Children.Find<ButtonWidget>("Play").IsClicked)
			{
				DialogsManager.ShowDialog(null, new AddServerDialog((name, ip) =>
				{
					var connect = new Connect
					{
						name = name,
						ip = ip
					};
					ModsManager.Connects.Add(connect);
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
	}
}
