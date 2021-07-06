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
	public class PlayScreen : Screen
	{

		public static int ModChunkVer = 1;
		public ListPanelWidget m_worldsListWidget;
		public static int MaxWorlds = 300;
		public static string fName = "PlayScreen";
		public PlayScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
			LoadContents(this, node);
			m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
			Children.Find<BevelledButtonWidget>("Play").Text="创建服务器";
			ListPanelWidget worldsListWidget = m_worldsListWidget;
			worldsListWidget.ItemWidgetFactory = (Func<object, Widget>)Delegate.Combine(worldsListWidget.ItemWidgetFactory, (Func<object, Widget>)delegate (object item)
			{
				WorldInfo worldInfo = (WorldInfo)item;
				XElement node2 = ContentManager.Get<XElement>("Widgets/SavedWorldItem");
				ContainerWidget containerWidget = (ContainerWidget)Widget.LoadWidget(this, node2, null);
				LabelWidget labelWidget = containerWidget.Children.Find<LabelWidget>("WorldItem.Name");
				LabelWidget labelWidget2 = containerWidget.Children.Find<LabelWidget>("WorldItem.Details");
				containerWidget.Tag = worldInfo;
				if(!worldInfo.IsNetProject)labelWidget.Text = worldInfo.WorldSettings.Name;
				else labelWidget.Text = worldInfo.WorldSettings.Name+"[联机档]";
				labelWidget2.Text = string.Format("{0} | {1:dd MMM yyyy HH:mm} | {2} | {3} | {4}", DataSizeFormatter.Format(worldInfo.Size),
					worldInfo.LastSaveTime.ToLocalTime(),
					(worldInfo.PlayerInfos.Count > 1) ? string.Format(LanguageControl.GetContentWidgets(fName, 9), worldInfo.PlayerInfos.Count) : string.Format(LanguageControl.GetContentWidgets(fName, 10), 1),
					LanguageControl.Get("GameMode", worldInfo.WorldSettings.GameMode.ToString()),
					LanguageControl.Get("EnvironmentBehaviorMode", worldInfo.WorldSettings.EnvironmentBehaviorMode.ToString()));
				if (worldInfo.SerializationVersion != VersionsManager.SerializationVersion)
				{
					labelWidget2.Text = labelWidget2.Text + " | " + (string.IsNullOrEmpty(worldInfo.SerializationVersion) ? LanguageControl.GetContentWidgets("Usual", "Unknown") : ("(" + worldInfo.SerializationVersion + ")"));
				}
				return containerWidget;
			});
			m_worldsListWidget.ScrollPosition = 0f;
			m_worldsListWidget.ScrollSpeed = 0f;
			m_worldsListWidget.ItemClicked += delegate (object item)
			{
				if (item != null && m_worldsListWidget.SelectedItem == item)
				{
					Play(item);
				}
			};
		}

		public override void Enter(object[] parameters)
		{
			BusyDialog dialog = new BusyDialog(LanguageControl.GetContentWidgets(fName, 5), null);
			DialogsManager.ShowDialog(null, dialog);
			Task.Run(delegate
			{
				WorldInfo selectedItem = (WorldInfo)m_worldsListWidget.SelectedItem;
				WorldsManager.UpdateWorldsList();
				List<WorldInfo> worldInfos = new List<WorldInfo>(WorldsManager.WorldInfos);
				worldInfos.Sort((WorldInfo w1, WorldInfo w2) => DateTime.Compare(w2.LastSaveTime, w1.LastSaveTime));
				Dispatcher.Dispatch(delegate
				{
					m_worldsListWidget.ClearItems();
					foreach (WorldInfo item in worldInfos)
					{
						m_worldsListWidget.AddItem(item);
					}
					if (selectedItem != null)
					{
						m_worldsListWidget.SelectedItem = worldInfos.FirstOrDefault((WorldInfo wi) => wi.DirectoryName == selectedItem.DirectoryName);
					}
					DialogsManager.HideDialog(dialog);
				});
			});
		}
		public static void SaveLoadedModInfo(Stream stream)
		{
			BinaryWriter binaryWriter = new BinaryWriter(stream);
			binaryWriter.Write(1);//版本标识
			binaryWriter.Write(ModsManager.LoadedMods.Count);//加载的mod数量
			foreach (ModInfo modInfo in ModsManager.LoadedMods)
			{
				binaryWriter.Write(modInfo.Name);//名字
				binaryWriter.Write(modInfo.Version);//版本
				if (string.IsNullOrEmpty(modInfo.ScVersion)) binaryWriter.Write("0");
				else
					binaryWriter.Write(modInfo.ScVersion);//程序版本
			}
			binaryWriter.Close();
		}
		public override void Update()
		{
			if (m_worldsListWidget.SelectedItem != null && WorldsManager.WorldInfos.IndexOf((WorldInfo)m_worldsListWidget.SelectedItem) < 0)
			{
				m_worldsListWidget.SelectedItem = null;
			}
			Children.Find<LabelWidget>("TopBar.Label").Text = string.Format(LanguageControl.GetContentWidgets(fName, 6), m_worldsListWidget.Items.Count);
			Children.Find("Play").IsEnabled = (m_worldsListWidget.SelectedItem != null);
			Children.Find("Properties").IsEnabled = (m_worldsListWidget.SelectedItem != null);
			if (Children.Find<ButtonWidget>("Play").IsClicked && m_worldsListWidget.SelectedItem != null)
			{
#if NOGUI
				AlertDialog alertDialog = new AlertDialog("提示","是否创建服务器\n\n服务器地址 "+CommonLib.GetInnerIp()+":"+SettingsManager.ServerPort,"是","否",() => { DialogsManager.HideAllDialogs();},()=> {
#else
				AlertDialog alertDialog = new AlertDialog("提示","是否创建服务器","是","否",() => { DialogsManager.HideAllDialogs();},()=> {
#endif
					CommonLib.StartServer();
					if (CommonLib.Net.IsServer)
					{
						CommonLib.UpdateWorkType();
						Play(m_worldsListWidget.SelectedItem);
					}
					else
					{
						DialogsManager.HideAllDialogs();
						DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败", "确定", null, (txt) => { DialogsManager.HideAllDialogs(); }));
					}
				});
				DialogsManager.ShowDialog(null, alertDialog);
			}
			if (Children.Find<ButtonWidget>("NewWorld").IsClicked)
			{
				if (WorldsManager.WorldInfos.Count >= MaxWorlds)
				{
					DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.GetContentWidgets(fName, 7), string.Format(LanguageControl.GetContentWidgets(fName, 8), MaxWorlds), LanguageControl.GetContentWidgets("Usual", "ok"), null, null));
				}
				else
				{
					ScreensManager.SwitchScreen("NewWorld");
					m_worldsListWidget.SelectedItem = null;
				}
			}
			if (Children.Find<ButtonWidget>("Properties").IsClicked && m_worldsListWidget.SelectedItem != null)
			{
				WorldInfo worldInfo = (WorldInfo)m_worldsListWidget.SelectedItem;
				ScreensManager.SwitchScreen("ModifyWorld", worldInfo.DirectoryName, worldInfo.WorldSettings);
			}
			if (base.Input.Back || base.Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
			{
				ScreensManager.SwitchScreen("MainMenu");
				m_worldsListWidget.SelectedItem = null;
			}
		}

		public void Play(object item)
		{
			DialogsManager.HideAllDialogs();
			WorldInfo worldInfo = (WorldInfo)item;
			List<ModInfo> modInfos = new List<ModInfo>();
			string moddatapath = Storage.CombinePaths(worldInfo.DirectoryName, "mod.dat");
			Stream stream1;
			if(!Storage.FileExists(moddatapath))stream1 = Storage.OpenFile(moddatapath, OpenFileMode.CreateOrOpen);
			else stream1= Storage.OpenFile(moddatapath, OpenFileMode.ReadWrite);
			if (stream1.Length == 0)
			{
				SaveLoadedModInfo(stream1);
			}
			else
			{
				BinaryReader binaryReader = new BinaryReader(stream1);
				if (binaryReader.BaseStream.Length > 0 && binaryReader.ReadInt32() != ModChunkVer)
				{
					SaveLoadedModInfo(stream1);
				}
				else
				{
					int count = binaryReader.ReadInt32();
					for (int i = 0; i < count; i++)
					{
                        ModInfo modInfo = new ModInfo
                        {
                            Name = binaryReader.ReadString(),
                            Version = binaryReader.ReadUInt32(),
                            ScVersion = binaryReader.ReadString()
                        };
                        bool found = false;
						foreach (ModInfo info in ModsManager.LoadedMods)
						{
							if (info.Name == modInfo.Name)
							{
								found = true;
								break;
							}
						}
						if (!found) modInfos.Add(modInfo);
					}
				}
			}
			string text = "";
			foreach (ModInfo mod in modInfos)
			{
				text += $"{mod.Name}  版本:{mod.Version}\n";
			}
			if (modInfos.Count > 0)
			{
				AlertDialog messageDialog = new AlertDialog("该存档缺少下列Mod，是否继续?", text, "继续", "取消", () => {
					DialogsManager.HideAllDialogs();
				}, () => {
					stream1 = Storage.OpenFile(moddatapath, OpenFileMode.ReadWrite);
					SaveLoadedModInfo(stream1);
					ScreensManager.SwitchScreen("GameLoading", item, null);
					DialogsManager.HideAllDialogs();
				});
				DialogsManager.ShowDialog(null, messageDialog);
			}
			else
			{
				if (worldInfo.IsNetProject)
				{
					if (CommonLib.GetCurrentWorkType() != WorkType.Server)
					{
						CommonLib.StartServer();
					}
					if (CommonLib.GetCurrentWorkType() == WorkType.Server)
					{
						CommonLib.UpdateWorkType();
						ScreensManager.SwitchScreen("GameLoading", item, null);
					}
					else
					{
						DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败，端口已被占用", "确定", null, (txt) => { DialogsManager.HideAllDialogs(); }));
					}
				}
				else
				{
					ScreensManager.SwitchScreen("GameLoading", item, null);
				}
			}
			stream1.Close();
			m_worldsListWidget.SelectedItem = null;
		}
	}
}
