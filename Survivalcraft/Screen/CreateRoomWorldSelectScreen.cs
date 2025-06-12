using Engine;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Game
{
    public class CreateRoomWorldSelectScreen : Screen
    {
        private ListPanelWidget m_worldsListWidget;
        private BevelledButtonWidget m_createRoomButton;
        private BevelledButtonWidget m_newWorldButton;
        private BevelledButtonWidget m_worldPropertiesButton;
        private BevelledButtonWidget m_backButton;

        public CreateRoomWorldSelectScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/CreateRoomWorldSelectScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            m_worldsListWidget = Children.Find<ListPanelWidget>("WorldsList");
            m_createRoomButton = Children.Find<BevelledButtonWidget>("CreateRoom");
            m_newWorldButton = Children.Find<BevelledButtonWidget>("NewWorld");
            m_worldPropertiesButton = Children.Find<BevelledButtonWidget>("Properties");
            m_backButton = Children.Find<BevelledButtonWidget>("Back");

            // 设置世界列表项工厂
            m_worldsListWidget.ItemWidgetFactory = CreateWorldWidget;
            m_worldsListWidget.ItemClicked += OnWorldClicked;
        }

        private Widget CreateWorldWidget(object item)
        {
            var worldInfo = (WorldInfo)item;
            XElement node = ContentManager.Get<XElement>("Widgets/SavedWorldItem");
            var containerWidget = (ContainerWidget)Widget.LoadWidget(this, node, null);

            // 设置世界名称
            containerWidget.Children.Find<LabelWidget>("WorldItem.Name").Text = worldInfo.WorldSettings.Name;

            // 设置世界详细信息
            var detailsLabel = containerWidget.Children.Find<LabelWidget>("WorldItem.Details");
            detailsLabel.Text = string.Format("{0} | {1} | {2}",
                LanguageControl.Get("GameMode", worldInfo.WorldSettings.GameMode.ToString()),
                LanguageControl.Get("EnvironmentBehaviorMode", worldInfo.WorldSettings.EnvironmentBehaviorMode.ToString()),
                DataSizeFormatter.Format(worldInfo.Size));

            // 如果版本不匹配，显示版本信息
            if (worldInfo.SerializationVersion != VersionsManager.SerializationVersion)
            {
                detailsLabel.Text = detailsLabel.Text + " | " + 
                    (string.IsNullOrEmpty(worldInfo.SerializationVersion) ? 
                        LanguageControl.GetContentWidgets("Usual", "Unknown") : 
                        ("(" + worldInfo.SerializationVersion + ")"));
            }

            return containerWidget;
        }

        private void OnWorldClicked(object item)
        {
            // 双击世界时直接创建房间
            if (item != null && m_worldsListWidget.SelectedItem == item)
            {
                CreateRoom(item);
            }
        }

        public override void Enter(object[] parameters)
        {
            // 显示加载对话框
            var dialog = new BusyDialog("正在加载世界列表...", null);
            DialogsManager.ShowDialog(null, dialog);

            // 异步加载世界列表
            Task.Run(() =>
            {
                var selectedItem = (WorldInfo)m_worldsListWidget.SelectedItem;
                WorldsManager.UpdateWorldsList();
                var worldInfos = new List<WorldInfo>(WorldsManager.WorldInfos);
                
                // 按最后保存时间排序
                worldInfos.Sort((WorldInfo w1, WorldInfo w2) => DateTime.Compare(w2.LastSaveTime, w1.LastSaveTime));

                // 在主线程中更新UI
                Dispatcher.Dispatch(() =>
                {
                    m_worldsListWidget.ClearItems();
                    foreach (WorldInfo worldInfo in worldInfos)
                    {
                        m_worldsListWidget.AddItem(worldInfo);
                    }

                    // 恢复之前选中的世界
                    if (selectedItem != null)
                    {
                        m_worldsListWidget.SelectedItem = worldInfos.FirstOrDefault(wi => wi.DirectoryName == selectedItem.DirectoryName);
                    }

                    DialogsManager.HideDialog(dialog);
                });
            });
        }

        public override void Update()
        {
            base.Update();

            // 检查选中的世界是否仍然存在
            if (m_worldsListWidget.SelectedItem != null && 
                WorldsManager.WorldInfos.IndexOf((WorldInfo)m_worldsListWidget.SelectedItem) < 0)
            {
                m_worldsListWidget.SelectedItem = null;
            }

            // 更新标题显示世界数量
            Children.Find<LabelWidget>("TopBar.Label").Text = $"选择世界创建房间 ({m_worldsListWidget.Items.Count})";

            // 更新按钮状态
            bool hasSelectedWorld = m_worldsListWidget.SelectedItem != null;
            m_createRoomButton.IsEnabled = hasSelectedWorld;
            m_worldPropertiesButton.IsEnabled = hasSelectedWorld;

            // 处理按钮点击
            if (m_createRoomButton.IsClicked && hasSelectedWorld)
            {
                CreateRoom(m_worldsListWidget.SelectedItem);
            }

            if (m_newWorldButton.IsClicked)
            {
                CreateNewWorld();
            }

            if (m_worldPropertiesButton.IsClicked && hasSelectedWorld)
            {
                ShowWorldProperties();
            }

            if (m_backButton.IsClicked)
            {
                OnBackClicked();
            }
        }

        private void CreateRoom(object item)
        {
            var worldInfo = (WorldInfo)item;
            
            // 显示确认对话框
            var alertDialog = new AlertDialog(
                "创建房间", 
                $"是否使用世界 \"{worldInfo.WorldSettings.Name}\" 创建房间？\n\n服务器将在端口 {SettingsManager.ServerPort} 上运行",
                "创建", 
                "取消", 
                () => {
                    // 确认创建房间
                    StartServer(worldInfo);
                }, 
                DialogsManager.HideAllDialogs
            );
            
            DialogsManager.ShowDialog(null, alertDialog);
        }

        private void StartServer(WorldInfo worldInfo)
        {
            try
            {
                // 设置世界为服务器模式
                worldInfo.WorldSettings.RunServer = true;
                
                Log.Information($"开始创建房间，使用世界: {worldInfo.WorldSettings.Name}");
                
                // 启动服务器
                if (CommonLib.StartServer())
                {
                    // 跳转到游戏加载界面
                    ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
                }
                else
                {
                    // 服务器启动失败
                    DialogsManager.ShowDialog(this, new MessageDialog(
                        "错误", 
                        "创建房间失败：端口被占用或网络错误", 
                        "确定", 
                        null, 
                        (txt) => {
                            CommonLib.Net.StopImmediate();
                            DialogsManager.HideAllDialogs();
                        }
                    ));
                }
            }
            catch (Exception ex)
            {
                Log.Error($"创建房间失败: {ex.Message}");
                DialogsManager.ShowDialog(null, new MessageDialog(
                    "错误", 
                    $"创建房间失败: {ex.Message}", 
                    "确定", 
                    null, 
                    null
                ));
            }
        }

        private void CreateNewWorld()
        {
            // 检查世界数量限制
            if (WorldsManager.WorldInfos.Count >= PlayScreen.MaxWorlds)
            {
                DialogsManager.ShowDialog(null, new MessageDialog(
                    "提示", 
                    $"世界数量已达到上限 ({PlayScreen.MaxWorlds})", 
                    "确定", 
                    null, 
                    null
                ));
            }
            else
            {
                // 跳转到新建世界界面
                ScreensManager.SwitchScreen("NewWorld");
                m_worldsListWidget.SelectedItem = null;
            }
        }

        private void ShowWorldProperties()
        {
            var worldInfo = (WorldInfo)m_worldsListWidget.SelectedItem;
            ScreensManager.SwitchScreen("ModifyWorld", worldInfo.DirectoryName, worldInfo.WorldSettings);
        }

        private void OnBackClicked()
        {
            // 返回到网络游戏界面
            ScreensManager.SwitchScreen("NewNetPlay");
        }
    }
}
