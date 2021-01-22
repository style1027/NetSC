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
			public bool ReceiveMsg;
			public byte playerCount;
			public double startTime;
			public bool Checked;
			public double usedTime;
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

		public bool isChecking = false;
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
					labelWidget.Text = connect.name + " | " + connect.ip + $" ({connect.usedTime * 1000:0} ms)";
					labelWidget2.Text = $"{connect.playerCount}个玩家 | 模式: {LanguageControl.Get("GameMode", connect.gameMode.ToString())}";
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
							DialogsManager.ShowDialog(null, new AlertDialog("提示", "连接服务器失败", "确定", null, () => { DialogsManager.HideAllDialogs(); }, () => { DialogsManager.HideAllDialogs(); }));
						}
					});
					DialogsManager.ShowDialog(null, alertDialog);
				}
			};
		}
		public void UpdateList() {
			DialogsManager.ShowDialog(this, dialog);
			isChecking = true;
			new Thread(new ThreadStart(()=> {
				foreach (Connect connect in ModsManager.modSettings.connects)
				{
					if (connect.Checked)
					{
						continue;
					}
					connect.startTime = Time.RealTime;
					CommonLib.NetWorkClient.ConnectServer(connect.ip);
					if (CommonLib.NetWorkClient._connected)
					{
						connect.usedTime = Time.RealTime - connect.startTime;
						CommonLib.NetWorkClient.SendPackage(new Package(CommonLib.PackageFlag.ServerInfo));
						new Thread(new ThreadStart(() => {
							while (!connect.ReceiveMsg)
							{
								if (Time.RealTime - connect.startTime > 3 || CommonLib.NetWorkClient._server._packages == null)
								{
									connect.Checked = true;
									m_worldsListWidget.AddItem(connect);
									Thread.CurrentThread.Abort();
								}
								while (CommonLib.NetWorkClient.NextPackage(out Package p))
								{
									connect.ReceiveMsg = true;
									connect.Checked = true;
									Connect connect1 = CommonLib.DeSerializeServerInfo(p.Data);
									connect1.ip = connect.ip;
									connect1.name = connect.name;
									connect1.ReceiveMsg = true;
									if(!m_worldsListWidget.Items.Contains(connect1)) m_worldsListWidget.AddItem(connect1);
									CommonLib.NetWorkClient.DisconnectServer();
								}
							}
						})).Start();
					}
					else
					{
						if (!m_worldsListWidget.Items.Contains(connect)) m_worldsListWidget.AddItem(connect);
						connect.Checked = true;
					}
				}

			})).Start();
		}

		public override void Enter(object[] parameters)
		{
			UpdateList();
		}

        public override void Update()
		{
			if (isChecking) {
				bool flag = false;
				foreach (Connect connect1 in ModsManager.modSettings.connects)
				{
					if (Time.RealTime - connect1.startTime > 3)
					{
						connect1.Checked = true;
						if(!m_worldsListWidget.Items.Contains(connect1)) m_worldsListWidget.AddItem(connect1);
					}
					if (!connect1.Checked)
					{
						flag = true;
						break;
					}
				}
				if (!flag||ModsManager.modSettings.connects.Count==0) { DialogsManager.HideDialog(dialog); isChecking = false; }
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
