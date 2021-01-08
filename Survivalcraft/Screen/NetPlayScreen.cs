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
			Children.Find<ButtonWidget>("Properties").IsVisible = false;
			ListPanelWidget worldsListWidget = m_worldsListWidget;
			worldsListWidget.ItemWidgetFactory = (Func<object, Widget>)Delegate.Combine(worldsListWidget.ItemWidgetFactory, (Func<object, Widget>)delegate (object item)
			{
				Connect connect = (Connect)item;
				XElement node2 = ContentManager.Get<XElement>("Widgets/SavedWorldItem");
				ContainerWidget containerWidget = (ContainerWidget)Widget.LoadWidget(this, node2, null);
				LabelWidget labelWidget = containerWidget.Children.Find<LabelWidget>("WorldItem.Name");
				LabelWidget labelWidget2 = containerWidget.Children.Find<LabelWidget>("WorldItem.Details");
				if(connect.ReceiveMsg)labelWidget.Text = connect.name + " | " + connect.ip +$" ({connect.usedTime*1000:0} ms)";
				else labelWidget.Text = connect.name + " | " + connect.ip + $" (未开服)";
				labelWidget2.Text = $"{connect.playerCount}个玩家 | 模式: {connect.gameMode}";
				return containerWidget;
			});
			m_worldsListWidget.ScrollPosition = 0f;
			m_worldsListWidget.ScrollSpeed = 0f;
			m_worldsListWidget.ItemClicked += delegate (object item)
			{
				if (item!=null)
				{
					Connect connect = (Connect)item;
					AlertDialog alertDialog = new AlertDialog("提示", "是否连接服务器", "是", "否", () => {

						DialogsManager.HideAllDialogs();

					}, () => {
						CommonLib.NetWorkClient.ConnectServer(connect.ip, 8080);
						if (CommonLib.NetWorkClient._connected)
						{
							DialogsManager.HideAllDialogs();
							ScreensManager.SwitchScreen("GameLoading", item, null);
						}
						else
						{
							DialogsManager.ShowDialog(null, new AlertDialog("提示", "连接服务器失败", "确定", "确定", () => { DialogsManager.HideAllDialogs(); }, () => { DialogsManager.HideAllDialogs(); }));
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
					CommonLib.NetWorkClient.ConnectServer(connect.ip, 8080);
					if (CommonLib.NetWorkClient._connected)
					{
						CommonLib.NetWorkClient.SendPackage(new Package(CommonLib.PackageFlag.ServerInfo));
						new Thread(new ThreadStart(() => {
							while (!connect.ReceiveMsg)
							{
								while (CommonLib.NetWorkClient.NextPackage(out Package p))
								{
									connect.ReceiveMsg = true;
									connect.Checked = true;
									Connect connect1 = CommonLib.DeSerializeServerInfo(p.Data);
									connect1.ip = connect.ip;
									connect1.usedTime = Time.RealTime - connect.startTime;
									connect1.name = connect.name;
									connect1.ReceiveMsg = true;
									m_worldsListWidget.AddItem(connect1);
									CommonLib.NetWorkClient.DisconnectServer(false);
								}
								if (Engine.Time.RealTime - connect.startTime > 5) {
									connect.Checked = true;
									Thread.CurrentThread.Abort();
								}
							}
						})).Start();
					}
					else
					{
						m_worldsListWidget.AddItem(connect);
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
					if (!connect1.Checked)
					{
						flag = true;
						break;
					}
				}
				if (!flag||ModsManager.modSettings.connects.Count==0) { DialogsManager.HideDialog(dialog); isChecking = false; }
			}
			if (m_worldsListWidget.SelectedItem != null && ModsManager.modSettings.connects.IndexOf((Connect)m_worldsListWidget.SelectedItem) < 0)
			{
				m_worldsListWidget.SelectedItem = null;
			}
			if (Children.Find<ButtonWidget>("NewWorld").IsClicked) {
				if (m_worldsListWidget.SelectedItem != null) {
					ModsManager.modSettings.connects.Remove((Connect)m_worldsListWidget.SelectedItem);
					m_worldsListWidget.RemoveItem(m_worldsListWidget.SelectedItem);
				}
			}
			Children.Find<LabelWidget>("TopBar.Label").Text = string.Format(LanguageControl.GetContentWidgets(fName, 6), m_worldsListWidget.Items.Count);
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
				ScreensManager.SwitchScreen("MainMenu");
				m_worldsListWidget.SelectedItem = null;
			}
			m_worldsListWidget.SelectedItem = null;
		}
	}
}
