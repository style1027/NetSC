using Engine;
using Game.IPC;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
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

        // 用于直接调用的静态引用
        private static PlayScreen s_currentPlayScreen;
        private static BusyDialog s_currentBusyDialog;

        public PlayScreen()
        {
            XElement node = ContentManager.Get<XElement>("Screens/PlayScreen");
            LoadContents(this, node);
            m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
            Children.Find<BevelledButtonWidget>("Play").Text = "创建服务器";
            ListPanelWidget worldsListWidget = m_worldsListWidget;
            worldsListWidget.ItemWidgetFactory = (Func<object, Widget>)Delegate.Combine(worldsListWidget.ItemWidgetFactory, (Func<object, Widget>)delegate (object item)
            {
                var worldInfo = (WorldInfo)item;
                XElement node2 = ContentManager.Get<XElement>("Widgets/SavedWorldItem");
                var containerWidget = (ContainerWidget)LoadWidget(this, node2, null);
                LabelWidget labelWidget = containerWidget.Children.Find<LabelWidget>("WorldItem.Name");
                LabelWidget labelWidget2 = containerWidget.Children.Find<LabelWidget>("WorldItem.Details");
                containerWidget.Tag = worldInfo;
                labelWidget.Text = worldInfo.WorldSettings.Name;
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
            var dialog = new BusyDialog(LanguageControl.GetContentWidgets(fName, 5), null);
            DialogsManager.ShowDialog(null, dialog);
            Task.Run(delegate
            {
                var selectedItem = (WorldInfo)m_worldsListWidget.SelectedItem;
                WorldsManager.UpdateWorldsList();
                var worldInfos = new List<WorldInfo>(WorldsManager.WorldInfos);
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

        public override void Update()
        {
            if (m_worldsListWidget.SelectedItem != null && WorldsManager.WorldInfos.IndexOf((WorldInfo)m_worldsListWidget.SelectedItem) < 0)
            {
                m_worldsListWidget.SelectedItem = null;
            }
            Children.Find<LabelWidget>("TopBar.Label").Text = string.Format(LanguageControl.GetContentWidgets(fName, 6), m_worldsListWidget.Items.Count);
            Children.Find("Play").IsEnabled = m_worldsListWidget.SelectedItem != null;
            Children.Find("Properties").IsEnabled = m_worldsListWidget.SelectedItem != null;
            if (Children.Find<ButtonWidget>("Play").IsClicked && m_worldsListWidget.SelectedItem != null)
            {
#if NOGUI

				var alertDialog = new AlertDialog("提示", "是否创建服务器\n\n服务器地址 " + CommonLib.GetInnerIp() + ":" + SettingsManager.ServerPort, "是", "否", () => {
#else
                var alertDialog = new AlertDialog("提示", "是否创建服务器", "是", "否", () =>
                {
#endif
                    var info = (WorldInfo)(m_worldsListWidget.SelectedItem);
                    info.WorldSettings.RunServer = true;
                    Play(m_worldsListWidget.SelectedItem);
                }, DialogsManager.HideAllDialogs);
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
                var worldInfo = (WorldInfo)m_worldsListWidget.SelectedItem;
                ScreensManager.SwitchScreen("ModifyWorld", worldInfo.DirectoryName, worldInfo.WorldSettings);
            }
            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                ScreensManager.SwitchScreen("MainMenu");
                m_worldsListWidget.SelectedItem = null;
            }
        }

        public void Play(object item)
        {
            DialogsManager.HideAllDialogs();
            var worldInfo = (WorldInfo)item;
            ModsManager.HookAction("BeforeGameLoading", loader =>
            {
                item = loader.BeforeGameLoading(this, item);
                return true;
            });
            var modInfos = new List<ModInfo>();
            m_worldsListWidget.SelectedItem = null;
            if (DimensionManager.UseDimension && !IPCManager.IsIPClient)
            {
                // 显示等待对话框
                var busyDialog = new BusyDialog("正在启动世界服务器", "请等待子进程加载世界...");
                DialogsManager.ShowDialog(this, busyDialog);

                // 存储当前实例和对话框引用，供OnDimensionStarted方法使用
                s_currentPlayScreen = this;
                s_currentBusyDialog = busyDialog;

                // 使子服务端进程启动世界
                var startDimensionCommand = new IpcMessage()
                {
                    Type = IpcCommandType.Execute,
                    Content = "StartDimension",
                    SenderId = "ParentProcess"
                };

                Task.Run(async () =>
                {
                    try
                    {
                        await IPCManager.SendIPCMessage(startDimensionCommand);
                        Log.Information("[父进程] 已发送StartDimension命令到子进程");
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"发送StartDimension命令失败: {ex.Message}");
                        // 如果发送失败，隐藏对话框并显示错误
                        Dispatcher.Dispatch(() =>
                        {
                            DialogsManager.HideDialog(busyDialog);
                            DialogsManager.ShowDialog(this, new MessageDialog("错误", "启动子进程失败", "确定", null, null));
                        });
                    }
                });

                return;
            }
            if (SettingsManager.AllowLanConnection)
            {
                if (CommonLib.StartServer())
                {
                    ScreensManager.SwitchScreen("GameLoading", item, null);
                }
                else
                {
                    DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败：端口被占用", "确定", null, (txt) => { CommonLib.Net.StopImmediate(); DialogsManager.HideAllDialogs(); }));
                }
            }
            else
            {
                ScreensManager.SwitchScreen("GameLoading", item, null);
            }
        }

        private void OnDimensionStartedInternal(BusyDialog busyDialog)
        {
            // 隐藏等待对话框
            DialogsManager.HideDialog(busyDialog);

            // 父进程收到启动完成信息
            Log.Information("[父进程] 收到子进程世界启动完成通知");

            // 进入服务器
            if (CommonLib.Resolve("127.0.0.1", out IPEndPoint endpoint))
            {
                ScreensManager.SwitchScreen("GameLoading", null, null, endpoint, null);
            }
        }

        public static void OnDimensionStarted()
        {
            // 当所有子进程都启动完的时候，直接调用处理逻辑
            if (s_currentPlayScreen != null && s_currentBusyDialog != null)
            {
                s_currentPlayScreen.OnDimensionStartedInternal(s_currentBusyDialog);

                // 清理静态引用
                s_currentPlayScreen = null;
                s_currentBusyDialog = null;
            }
            else
            {
                Log.Warning("OnDimensionStarted called but no current PlayScreen or BusyDialog reference");
            }
        }
    }
}
