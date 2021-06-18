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

		public static int ModChunkVer = 1;
		public ListPanelWidget m_worldsListWidget;
		public static int MaxWorlds = 300;
		public static string fName = "NetPlayScreen";
		
		public enum ConnectState
        {
			Checking,
			Avaliable,
			Unavaliable
        }

		public class Connect
		{
			public string name;
			public string ip;
			public string version;
			public byte playerCount;
			public ConnectState state;
			public long usedTime;
			public GameMode gameMode;

            public override int GetHashCode()
            {
                return ip.GetHashCode();
            }
            
			public override bool Equals(object obj)
            {
				Connect connect = (Connect)obj;
				if (connect == null) return false;
                return connect.ip == ip;
            }

            public override string ToString()
            {
				return $"{name} | {ip}";
            }
        }

		List<Task> runningTasks = new List<Task>();

		public NetPlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<ButtonWidget>("NewWorld").Text="删除服务器";
			Children.Find<ButtonWidget>("Play").Text = "添加服务器";
			Children.Find<ButtonWidget>("Properties").Text = "刷新列表";
			m_worldsListWidget.ItemWidgetFactory += (obj)=>
			{
				Connect connect = (Connect)obj;
				StackPanelWidget stackPanelWidget = new StackPanelWidget() { Direction=LayoutDirection.Vertical};
				LabelWidget labelWidget = new LabelWidget();
				labelWidget.Name = "line1";
				LabelWidget labelWidget2 = new LabelWidget();
				labelWidget2.Name = "line2";
				switch (connect.state)
				{
					case ConnectState.Avaliable:
						labelWidget.Text = $"{connect} ({connect.usedTime:0} ms)";
						labelWidget.Color = Color.LightGreen;
						labelWidget2.Text = $"{connect.version} | {connect.playerCount}个玩家 | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}";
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
				if (item is Connect && m_worldsListWidget.SelectedItem != null)
				{
					Connect connect = (Connect)item;
					AlertDialog alertDialog = new AlertDialog("提示", "是否连接服务器", "是", "否", () => {

						DialogsManager.HideAllDialogs();

					}, () => {
						if (CommonLib.Resolve(connect.ip, out IPEndPoint ep) && CommonLib.NetWorkClient.ConnectServer(ep))
                        {
							DialogsManager.HideAllDialogs();
							ScreensManager.SwitchScreen("GameLoading", item, null);
						}
						else
						{
							DialogsManager.ShowDialog(null, new AlertDialog("提示", "连接服务器失败", "确定", null, DialogsManager.HideAllDialogs));
						}
					});
					DialogsManager.ShowDialog(null, alertDialog);
				}
			};
		}

		public void UpdateList()
		{
			m_worldsListWidget.ClearItems();
			foreach (Connect connect in ModsManager.modSettings.connects)
			{
				m_worldsListWidget.AddItem(connect);
			}
		}

		private static void CheckConnect(Connect c)
		{
			var listener = new EventBasedNetListener();
			var net = new NetManager(listener);
			try
            {
				net.UnconnectedMessagesEnabled = true;
				net.Start();
				c.state = ConnectState.Checking;
				if (CommonLib.Resolve(c.ip, out IPEndPoint cep))
				{
					Stopwatch s = Stopwatch.StartNew();
					listener.NetworkReceiveUnconnectedEvent += (ep, r, ty) =>
					{
						Log.Information($"recieve unconnected from {ep}, {c.state}, {r.AvailableBytes}");
						if (ep.Address.Equals(cep.Address))
						{
							c.state = ConnectState.Avaliable;
							c.usedTime = s.ElapsedMilliseconds;
							r.GetByte();
							Package p = Package.MakePackage(null, r);
							CommonLib.DeSerializeServerInfo(p.Data, c);
						}
					};

					while (s.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT && c.state == ConnectState.Checking)
					{
						var res = net.SendUnconnectedMessage(new Package(CommonLib.PackageFlag.ServerInfo, null, null).Serialize(), cep);
						Log.Information($"send unconnected to {cep}, {res}");
						Thread.Sleep(200);
						net.PollEvents();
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
            }
		}

		private void RefreshConnects()
        {
			foreach (Connect c in ModsManager.modSettings.connects)
            {
				c.state = ConnectState.Checking;
				runningTasks.Add(Task.Run(() => CheckConnect(c)));
			}
			UpdateList();
		}

		public override void Enter(object[] parameters)
		{
			RefreshConnects();
		}

        public override void Update()
		{
			bool flag = false;
			for (int i = runningTasks.Count - 1; i >= 0; i--)
            {
				if (runningTasks[i].IsCompleted)
                {
					runningTasks.RemoveAt(i);
					flag = true;
                }
            }
			if (flag)
            {
				UpdateList();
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
			Children.Find<LabelWidget>("TopBar.Label").Text = "服务器列表("+ModsManager.modSettings.connects.Count+")";
			if (Children.Find<ButtonWidget>("Play").IsClicked)
			{
				DialogsManager.ShowDialog(null,new AddServerDialog((name,ip)=> {
                    Connect connect = new Connect
                    {
                        name = name,
                        ip = ip
                    };
                    ModsManager.modSettings.connects.Add(connect);
					runningTasks.Add(Task.Run(() => CheckConnect(connect)));
					UpdateList();
				}));
			}
			if (base.Input.Back || base.Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
			{
				ScreensManager.SwitchScreen("MainMenu");
				m_worldsListWidget.SelectedItem = null;
			}
		}
	}
}
