using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Engine;

namespace Game
{
    public class CreateRoomDialog : Dialog
    {
        // UI组件
        private ListPanelWidget m_worldsListWidget;
        private LabelWidget m_worldCountLabel;
        private ButtonWidget m_newWorldButton;
        private ButtonWidget m_createButton;
        private ButtonWidget m_cancelButton;

        public CreateRoomDialog()
        {
            XElement node = ContentManager.Get<XElement>("Dialogs/CreateRoomDialog");
            LoadContents(this, node);
            
            // 获取UI组件引用
            m_worldsListWidget = Children.Find<ListPanelWidget>("CreateRoom.WorldsList");
            m_worldCountLabel = Children.Find<LabelWidget>("CreateRoom.WorldCountLabel");
            m_newWorldButton = Children.Find<ButtonWidget>("CreateRoom.NewWorldButton");
            m_createButton = Children.Find<ButtonWidget>("CreateRoom.CreateButton");
            m_cancelButton = Children.Find<ButtonWidget>("CreateRoom.CancelButton");
            
            // 设置事件处理
            m_worldsListWidget.ItemWidgetFactory = CreateWorldWidget;
            m_worldsListWidget.ItemClicked += OnWorldClicked;
            
            // 加载世界列表
            LoadWorldsList();
        }

        private void LoadWorldsList()
        {
            // 显示加载对话框
            var busyDialog = new BusyDialog("正在加载世界列表...", null);
            DialogsManager.ShowDialog(this, busyDialog);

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

                    // 更新世界数量显示
                    UpdateWorldCountLabel();

                    DialogsManager.HideDialog(busyDialog);
                });
            });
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
            // 更新创建房间按钮状态
            m_createButton.IsEnabled = item != null;
        }

        private void UpdateWorldCountLabel()
        {
            m_worldCountLabel.Text = $"世界列表 ({m_worldsListWidget.Items.Count}):";
        }

        public override void Update()
        {
            // 检查选中的世界是否仍然存在
            if (m_worldsListWidget.SelectedItem != null && 
                WorldsManager.WorldInfos.IndexOf((WorldInfo)m_worldsListWidget.SelectedItem) < 0)
            {
                m_worldsListWidget.SelectedItem = null;
                m_createButton.IsEnabled = false;
            }

            if (m_cancelButton.IsClicked || Input.Cancel)
            {
                DialogsManager.HideDialog(this);
            }
            else if (m_newWorldButton.IsClicked)
            {
                OnNewWorldClicked();
            }
            else if (m_createButton.IsClicked)
            {
                OnCreateRoomClicked();
            }
        }

        private void OnNewWorldClicked()
        {
            // 检查世界数量限制
            if (WorldsManager.WorldInfos.Count >= PlayScreen.MaxWorlds)
            {
                DialogsManager.ShowDialog(this, new MessageDialog(
                    "提示", 
                    $"世界数量已达到上限 ({PlayScreen.MaxWorlds})", 
                    "确定", 
                    null, 
                    null
                ));
            }
            else
            {
                // 隐藏当前对话框，跳转到新建世界界面
                DialogsManager.HideDialog(this);
                ScreensManager.SwitchScreen("NewWorld");
            }
        }

        private void OnCreateRoomClicked()
        {
            var selectedWorld = (WorldInfo)m_worldsListWidget.SelectedItem;
            if (selectedWorld != null)
            {
                // 隐藏当前对话框，跳转到房间设置界面
                DialogsManager.HideDialog(this);
                var roomSettingsScreen = ScreensManager.FindScreen<RoomSettingsScreen>("RoomSettings");
                if (roomSettingsScreen != null)
                {
                    roomSettingsScreen.Initialize(selectedWorld);
                    ScreensManager.SwitchScreen("RoomSettings");
                }
            }
        }
    }
}
