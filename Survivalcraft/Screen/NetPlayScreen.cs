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
		public class ServerList {
			public List<Connect> list;
		}
		public class Connect
		{
			public string name;
			public string ip;
			public string version;
			public byte playerCount;
			public ConnectState state;
			public long ValidTime;
			public long usedTime;
			public GameMode gameMode;
			public bool HasPassword;
			public byte maxCount;
			public string ServerPassword = string.Empty;
			public string Password = string.Empty;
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
		List<Task> runningTasks = new List<Task>();
		bool lookingForServer;
		bool firstEnter = true;
		List<Connect> localConnects = new List<Connect>();
		public NetPlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<ButtonWidget>("NewWorld").Text="删除服务器";
			Children.Find<ButtonWidget>("Play").Text = "添加服务器";
			Children.Find<ButtonWidget>("Properties").Text = "刷新列表";
			m_worldsListWidget.ItemWidgetFactory += (obj) =>
			{
				var connect = (Connect)obj;
				var stackPanelWidget = new StackPanelWidget() { Direction=LayoutDirection.Vertical};
				var labelWidget = new LabelWidget
				{
					Name = "line1"
				};
				var labelWidget2 = new LabelWidget
				{
					Name = "line2"
				};
				switch (connect.state)
				{
					case ConnectState.Avaliable:
						labelWidget.Text = $"{connect} ({connect.usedTime:0} ms)";
						labelWidget.Color = Color.LightGreen;
						labelWidget2.Text = $"{connect.version} | 玩家{connect.playerCount}/{connect.maxCount} | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}";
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
			m_worldsListWidget.ItemClicked += delegate (object item)
			{
				if (item is Connect connect && m_worldsListWidget.SelectedItem != null)
				{
					CommonLib.IsOfflineMode = false;
					if (string.IsNullOrEmpty(SettingsManager.ScpboxAccessToken))
					{
						DialogsManager.ShowDialog(this, new AlertDialog("提示", "未登录社区，是否使用离线模式", "是", "否", DialogsManager.HideAllDialogs, () =>
						{
							CommonLib.IsOfflineMode = true;
							if (connect.HasPassword && connect.Password != connect.ServerPassword)
							{
								DialogsManager.HideAllDialogs();
								DialogsManager.ShowDialog(this, new TextBoxDialog("请输入房间密码", "", 16, (obj) =>
								{
									connect.Password = obj;
									if (connect.HasPassword && connect.Password != connect.ServerPassword)
									{
										DialogsManager.ShowDialog(this, new MessageDialog("提示", "密码输入错误", "确定", "取消", btn => { DialogsManager.HideAllDialogs(); }));
									}
									else ConnectTo(connect);
								}));
							}
							else
							{
								ConnectTo(connect);
							}
						}));
					}
					else
                    {
						var alertDialog = new AlertDialog("提示", "是否连接服务器（社区账号已登录）", "是", "否", DialogsManager.HideAllDialogs, () =>
						{
							if (connect.HasPassword && connect.Password != connect.ServerPassword)
							{
								DialogsManager.HideAllDialogs();
								DialogsManager.ShowDialog(this, new TextBoxDialog("请输入房间密码", "", 16, (obj) =>
								{
									connect.Password = obj;
									if (connect.Password != connect.ServerPassword)
									{
										DialogsManager.ShowDialog(this, new MessageDialog("提示", "密码输入错误", "确定", "取消", btn => { DialogsManager.HideAllDialogs(); }));
									}
									else ConnectTo(connect);
								}));
							}
							else
							{
								ConnectTo(connect);
							}
						});
						DialogsManager.ShowDialog(this, alertDialog);
					}
				}
			};
		}

		public void ConnectTo(Connect connect)
		{
			Connect connect1 = ModsManager.modSettings.connects.Find(x => x.ip == connect.ip && x.gameMode == connect.gameMode);
			//如果本地没有，则保存到本地
			if (connect1 == null)
			{
				//ModsManager.modSettings.connects.Add(connect);
			}
			else
			{
				connect1.ServerPassword = connect.ServerPassword;
			}

			if (CommonLib.Resolve(connect.ip, out IPEndPoint ep))
			{
				DialogsManager.HideAllDialogs();
				ScreensManager.SwitchScreen("GameLoading", null, null, ep);
			}
			else
			{
				DialogsManager.ShowDialog(null, new AlertDialog("提示", "连接服务器失败", "确定", null, DialogsManager.HideAllDialogs));
			}
		}

		public void UpdateList()
		{
			var selected = (Connect) m_worldsListWidget.SelectedItem;
			m_worldsListWidget.ClearItems();
			var list = new List<Connect>(localConnects);
			list.AddRange(ModsManager.modSettings.connects);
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
					var p = new Package(null, r);
					var c = new Connect();
					c.ip = ep.Address.ToString() + ":" + ep.Port;
					c.name = "[本地] " + r.GetString();
					c.version = r.GetString();
					c.playerCount = r.GetByte();
					c.maxCount = r.GetByte();
					c.gameMode = (GameMode)r.GetByte();
					c.HasPassword = r.GetBool();
					c.ServerPassword = r.GetString();
					c.state = ConnectState.Avaliable;
					c.usedTime = s.ElapsedMilliseconds;
					found(c);
				};

				while (s.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
				{
					net.SendBroadcast(new Package(null, PackageFlag.DiscoveryRequest).Writer, SettingsManager.DefaultBroadcastPort);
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
		private static void CheckConnect(Connect c)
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
							var p = new Package(null, r);
							c.version = r.GetString();
							c.playerCount = r.GetByte();
							c.maxCount = r.GetByte();
							c.gameMode = (GameMode)r.GetByte();
							c.HasPassword = r.GetBool();
							c.ServerPassword = r.GetString();
							c.state = ConnectState.Avaliable;
							c.usedTime = s.ElapsedMilliseconds;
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
		private void RefreshConnects()
        {
			foreach (Connect c in ModsManager.modSettings.connects)
            {
				c.state = ConnectState.Checking;
				runningTasks.Add(Task.Run(() => CheckConnect(c)));
			}
			localConnects.Clear();
			lookingForServer = true;
			WebManager.Get(SPMBoxExternalContentProvider.m_redirectUri + "/com/serverlist?version=" + ProjectNet.Server_Version, null, null, new CancellableProgress(), (data) => {
				Stream stream = ModsManager.BytesToStream(data);
				var streamReader = new StreamReader(stream);
				ServerList connects = ModsManager.DeserializeJson<ServerList>(streamReader.ReadToEnd());

				foreach (Connect c in connects.list)
				{
					Connect connect1 = localConnects.Find(x => x.ip == c.ip && x.gameMode == c.gameMode);
					if (connect1 != null) continue;
					c.state = ConnectState.Checking;
					localConnects.Add(c);
					runningTasks.Add(Task.Run(() => CheckConnect(c)));
				}
				UpdateList();
			}, (exp) => { });
			Task.Run(() => DiscoverLocalServers(c =>
			{
				if (localConnects.All(c2 => c2.name != c.name))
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
			if (firstEnter)
            {
				firstEnter = false;
				RefreshConnects();
            }
        }
		public override void Update()
		{
			for (int i = runningTasks.Count - 1; i >= 0; i--)
            {
				if (runningTasks[i].IsCompleted)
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
					ModsManager.modSettings.connects.Remove((Connect)m_worldsListWidget.SelectedItem);
					m_worldsListWidget.RemoveItem(m_worldsListWidget.SelectedItem);
				}
			}
			if (Children.Find<ButtonWidget>("Properties").IsClicked)
            {
				foreach (Connect c in ModsManager.modSettings.connects)
                {
					c.state = ConnectState.Checking;
                }
				RefreshConnects();
            }
			Children.Find<LabelWidget>("TopBar.Label").Text = "服务器列表(" + ModsManager.modSettings.connects.Count+")" + (lookingForServer ? "[寻找本地游戏中...]" : "");
			if (Children.Find<ButtonWidget>("Play").IsClicked)
			{
				DialogsManager.ShowDialog(null,new AddServerDialog((name,ip)=>
				{
                    var connect = new Connect
                    {
                        name = name,
                        ip = ip
                    };
                    ModsManager.modSettings.connects.Add(connect);
                    runningTasks.Add(Task.Run(() => CheckConnect(connect)));
					UpdateList();
				}));
			}
			if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
			{
				ScreensManager.SwitchScreen("MainMenu");
				m_worldsListWidget.SelectedItem = null;
			}
		}
        public override void Leave()
        {
        }
    }
}
