using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
			string name;
			string ip;
			int playerCount;
		}
		public NetPlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<ButtonWidget>("NewWorld").IsVisible = false;
			Children.Find<ButtonWidget>("Play").IsVisible = false;
			Children.Find<ButtonWidget>("Properties").Text = "输入地址";
			ListPanelWidget worldsListWidget = m_worldsListWidget;
			worldsListWidget.ItemWidgetFactory = (Func<object, Widget>)Delegate.Combine(worldsListWidget.ItemWidgetFactory, (Func<object, Widget>)delegate (object item)
			{
				XElement node2 = ContentManager.Get<XElement>("Widgets/SavedWorldItem");
				ContainerWidget containerWidget = (ContainerWidget)Widget.LoadWidget(this, node2, null);
				LabelWidget labelWidget = containerWidget.Children.Find<LabelWidget>("WorldItem.Name");
				LabelWidget labelWidget2 = containerWidget.Children.Find<LabelWidget>("WorldItem.Details");
				labelWidget.Text = "测试服务器";
				labelWidget2.Text = "0个玩家";
				return containerWidget;
			});
			m_worldsListWidget.ScrollPosition = 0f;
			m_worldsListWidget.ScrollSpeed = 0f;
			m_worldsListWidget.ItemClicked += delegate (object item)
			{
				if (m_worldsListWidget.SelectedItem == item)
				{
					AlertDialog alertDialog = new AlertDialog("提示", "是否连接服务器", "是", "否", () => {

						DialogsManager.HideAllDialogs();

					}, () => {
						CommonLib.NetWorkClient.ConnectServer(CommonLib.IP, 8080);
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
			m_worldsListWidget.AddItem(null);
		}


		public override void Enter(object[] parameters)
		{
			//BusyDialog dialog = new BusyDialog(LanguageControl.GetContentWidgets(fName, 5), null);
		}
		public override void Update()
		{
			if (m_worldsListWidget.SelectedItem != null && WorldsManager.WorldInfos.IndexOf((WorldInfo)m_worldsListWidget.SelectedItem) < 0)
			{
				m_worldsListWidget.SelectedItem = null;
			}

			Children.Find<LabelWidget>("TopBar.Label").Text = string.Format(LanguageControl.GetContentWidgets(fName, 6), m_worldsListWidget.Items.Count);
			if (Children.Find<ButtonWidget>("Properties").IsClicked)
			{
				DialogsManager.ShowDialog(null,new TextBoxDialog("输入服务器地址","",32,(text)=> {
					if (string.IsNullOrEmpty(text)) return;
					CommonLib.NetWorkClient.ConnectServer(text, 8080);
					if (CommonLib.NetWorkClient._connected)
					{
						DialogsManager.HideAllDialogs();
						ScreensManager.SwitchScreen("GameLoading", null, null);
					}
					else
					{
						DialogsManager.ShowDialog(null, new AlertDialog("提示", "连接服务器失败", "确定", "确定", () => { DialogsManager.HideAllDialogs(); }, () => { DialogsManager.HideAllDialogs(); }));
					}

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
