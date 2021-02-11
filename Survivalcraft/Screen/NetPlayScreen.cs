using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Game
{
	public class NetPlayScreen : Screen
	{

		public static int ModChunkVer = 1;
		public ListPanelWidget m_worldsListWidget;
		public static int MaxWorlds = 300;
		public static string fName = "NetPlayScreen";
		public class Connect{
			public string name;
			public string ip;
			public string version;
			public bool ReceiveMsg;
			public byte playerCount;
			public long startTime;
			public bool Checked;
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
                return connect.ip==ip;
            }
        }
		BusyDialog dialog = new BusyDialog("获取服务器列表中...", null);

		bool isChecking;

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
				LabelWidget labelWidget = new LabelWidget() { };
				LabelWidget labelWidget2 = new LabelWidget() { };
				if (connect.ReceiveMsg)
				{
					labelWidget.Text = connect.name + " | " + connect.ip + $" ({connect.usedTime:0} ms)";
					labelWidget2.Text = $"{connect.version} | {connect.playerCount}个玩家 | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}";
				}
				else labelWidget.Text = connect.name + " | " + connect.ip + $" (失败)";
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
						CommonLib.NetWorkClient.ConnectServer(connect.ip);
						if (CommonLib.NetWorkClient._connected)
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
		public void UpdateList() {
			DialogsManager.ShowDialog(this, dialog);
			isChecking = true;
			foreach (Connect connect in ModsManager.modSettings.connects)
			{
				if (connect.Checked)
				{
					continue;
				}
				new Thread(new ThreadStart(() => {
					connect.startTime = DateTime.Now.Millisecond;
					NetWorkClient client = new NetWorkClient();
					client.ConnectServer(connect.ip);
					if (client._connected)
					{
						Log.Information("connected");
						client.SendPackage(new Package(CommonLib.PackageFlag.ServerInfo, null, client.Self));
						
						while (client._connected)
						{
							if (DateTime.Now.Millisecond - connect.startTime > CommonLib.DISCONNECT_TIMEOUT)
                            {
								connect.Checked = true;
								return;
                            }
							if (client.NextPackage(out Package p))
                            {
								connect.usedTime = DateTime.Now.Millisecond - connect.startTime;
								connect.ReceiveMsg = true;
								connect.Checked = true;
								Connect connect1 = CommonLib.DeSerializeServerInfo(p.Data);
								connect1.ip = connect.ip;
								connect1.name = connect.name;
								connect1.ReceiveMsg = true;
								if (!m_worldsListWidget.Items.Contains(connect1)) m_worldsListWidget.AddItem(connect1);
								client.DisconnectServer();
							}
						}
					}
					else
					{
						if (!m_worldsListWidget.Items.Contains(connect)) m_worldsListWidget.AddItem(connect);
					}
					connect.Checked = true;
				})).Start();
			}
		}

		public override void Enter(object[] parameters)
		{
			UpdateList();
		}

        public override void Update()
		{
			if (isChecking && ModsManager.modSettings.connects.TrueForAll((c) => c.Checked))
            {
				isChecking = false;
				DialogsManager.HideDialog(dialog);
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
					c.Checked = false;
					c.ReceiveMsg = false;
                }
				m_worldsListWidget.ClearItems();
				UpdateList();
            }
			Children.Find<LabelWidget>("TopBar.Label").Text = "服务器列表("+ModsManager.modSettings.connects.Count+")";
			if (Children.Find<ButtonWidget>("Play").IsClicked)
			{
				DialogsManager.ShowDialog(null,new AddServerDialog((name,ip)=> {
					Connect connect = new Connect();
					connect.name = name;
					connect.ip = ip;
					ModsManager.modSettings.connects.Add(connect);
					UpdateList();				
				}));
			}
			if (base.Input.Back || base.Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
			{
				if (isChecking) DialogsManager.HideAllDialogs(); else {
					ScreensManager.SwitchScreen("MainMenu");
					m_worldsListWidget.SelectedItem = null;
				}
			}
		}
	}
}
