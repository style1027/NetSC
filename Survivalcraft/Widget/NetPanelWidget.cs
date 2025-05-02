using System.Linq;
using Engine;
using Engine.Graphics;

namespace Game
{
    /// <summary>
    /// 组队面板组件
    /// </summary>
    public class NetPanelWidget : CanvasWidget
    {
        /// <summary>
        /// 展示模式
        /// </summary>
        public enum ShowType
        {
            /// <summary>
            /// 在线玩家
            /// </summary>
            OnlinePlayers = 0,

            /// <summary>
            /// 队伍
            /// </summary>
            Team = 1,

            /// <summary>
            /// 黑名单
            /// </summary>
            BlackList = 2,
        }

        /// <summary>
        /// 游戏面板组件
        /// </summary>
        private readonly GameWidget GameWidget;

        /// <summary>
        /// 联机玩家列表组件
        /// </summary>
        public readonly NetPlayerListWidget PlayerListWidget, GroupPlayerListWidget, BlackPlayerListWidget;

        /// <summary>
        /// 位图按钮组件
        /// </summary>
        private readonly BitmapButtonWidget OpenGroupPlayerPanel,
            OpenOnlinePlayersPanel,
            OpenBlackPlayerPanel,
            HideOrOpenPanel;

        /// <summary>
        /// 创建和加入队伍组件
        /// </summary>
        public readonly NetGroupPanelWidget GroupPanelWidget;

        /// <summary>
        /// 玩家子系统
        /// </summary>
        public SubsystemPlayers subsystemPlayers;

        /// <summary>
        /// ??
        /// </summary>
        public PlayerData PlayerData;

        /// <summary>
        /// 当前展示列表
        /// </summary>
        private int _currentShowList;

        /// <summary>
        /// 更新的展示列表
        /// </summary>
        private int _newShowList;

        /// <summary>
        /// ??
        /// </summary>
        public CanvasWidget RightContoll = new CanvasWidget();

        /// <summary>
        /// 最大尺寸
        /// </summary>
        public Vector2 MaxSize = new Vector2(240, 120);

        /// <summary>
        /// 最小尺寸
        /// </summary>
        public Vector2 MinSize = new Vector2(28, 28);

        /// <summary>
        /// 图标尺寸
        /// </summary>
        public Vector2 IconSize = new Vector2(28, 20);

        public NetPanelWidget(GameWidget gameWidget)
        {
            var st1 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Players_Btn"), Vector2.Zero,
                Vector2.One);
            var st2 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Group_Btn"), Vector2.Zero,
                Vector2.One);
            var st3 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Black_Btn"), Vector2.Zero,
                Vector2.One);
            var st4 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Hide_Btn"), Vector2.Zero,
                Vector2.One);

            GameWidget = gameWidget;
            PlayerData = gameWidget.PlayerData;
            PlayerListWidget = new NetPlayerListWidget(PlayerData, ShowType.OnlinePlayers);
            GroupPlayerListWidget = new NetPlayerListWidget(PlayerData, ShowType.Team);
            BlackPlayerListWidget = new NetPlayerListWidget(PlayerData, ShowType.BlackList);
            GroupPanelWidget = new NetGroupPanelWidget(PlayerData);

            OpenOnlinePlayersPanel = new BitmapButtonWidget()
                { Size = IconSize, NormalSubtexture = st1, ClickedSubtexture = st1, Margin = new Vector2(2, 4) };
            OpenGroupPlayerPanel = new BitmapButtonWidget()
                { Size = IconSize, NormalSubtexture = st2, ClickedSubtexture = st2, Margin = new Vector2(2, 4) };
            OpenBlackPlayerPanel = new BitmapButtonWidget()
                { Size = IconSize, NormalSubtexture = st3, ClickedSubtexture = st3, Margin = new Vector2(2, 4) };
            HideOrOpenPanel = new BitmapButtonWidget()
                { Size = IconSize, NormalSubtexture = st4, ClickedSubtexture = st4, Margin = new Vector2(2, 4) };

            InitWidgets();
        }

        public void InitWidgets()
        {
            Size = MaxSize;
            var vertical_btn_panel = new StackPanelWidget() { Direction = LayoutDirection.Vertical };
            var horizontal_page_panel = new StackPanelWidget();

            #region 垂直功能按钮列表

            vertical_btn_panel.AddChildren(OpenOnlinePlayersPanel);
            vertical_btn_panel.AddChildren(new RectangleWidget()
                { FillColor = Color.White, Size = new Vector2(float.PositiveInfinity, 1) });
            vertical_btn_panel.AddChildren(OpenGroupPlayerPanel);
            if (PlayerData.ServerManager)
            {
                vertical_btn_panel.AddChildren(new RectangleWidget()
                    { FillColor = Color.White, Size = new Vector2(float.PositiveInfinity, 1) });
                vertical_btn_panel.AddChildren(OpenBlackPlayerPanel);
            }

            vertical_btn_panel.AddChildren(new RectangleWidget()
                { FillColor = Color.White, Size = new Vector2(float.PositiveInfinity, 1) });
            vertical_btn_panel.AddChildren(HideOrOpenPanel);

            #endregion

            AddChildren(new RectangleWidget() { FillColor = new Color(0, 0, 0, 75) });
            AddChildren(horizontal_page_panel);
            horizontal_page_panel.AddChildren(vertical_btn_panel);
            horizontal_page_panel.AddChildren(new RectangleWidget()
                { FillColor = Color.White, Size = new Vector2(1, float.PositiveInfinity) });
            horizontal_page_panel.AddChildren(RightContoll);
            RightContoll.AddChildren(GroupPanelWidget);
            RightContoll.AddChildren(PlayerListWidget);
            RightContoll.AddChildren(GroupPlayerListWidget);
            RightContoll.AddChildren(BlackPlayerListWidget);
            _currentShowList = 0;
            SetupOnlinePlayerList();
        }

        /// <summary>
        /// 在显示列表中循环切换
        /// </summary>
        public void CycleSwitch()
        {
            _newShowList = (_currentShowList + 1) % 3;
        }

        /// <summary>
        /// 创建队伍
        /// </summary>
        public void CreateTeam()
        {
            _newShowList = 1;
            GroupPanelWidget.CreateTeam();
        }

        /// <summary>
        /// 加入队伍
        /// </summary>
        public void JoinTeam()
        {
            _newShowList = 1;
            GroupPanelWidget.JoinTeam();
        }

        /// <summary>
        /// 离开队伍
        /// </summary>
        public void LeaveTeam()
        {
            if (_currentShowList != 1)
            {
                _newShowList = 1;
                return;
            }

            if (GroupPlayerListWidget.players.m_widgetsByIndex.Count == 0)
            {
                GroupPlayerListWidget.players.CreateListWidgets(GroupPlayerListWidget.players.m_items.Count);
            }

            var keyPair = GroupPlayerListWidget.players.m_widgetsByIndex.Where(pair =>
                {
                    if (pair.Value is PlayerItemWidget playerItem)
                    {
                        return PlayerData.PlayerGUID == playerItem.m_player.PlayerGUID;
                    }

                    return false;
                })
                .FirstOrDefault();

            if (keyPair.Value is PlayerItemWidget widget)
            {
                widget.LeaveTeam();
            }
        }

        /// <summary>
        /// 刷新显示列表
        /// </summary>
        public void RefreshView()
        {
            _currentShowList = _newShowList;

            switch (_currentShowList)
            {
                case 0:
                    SetupOnlinePlayerList();
                    break;
                case 1:
                    if (GameWidget.PlayerData.GroupKey != string.Empty) SetupGroupPlayerList();
                    else SetupGroupPanelList();
                    break;
                case 2:
                    SetupBlackPlayerList();
                    break;
            }
        }

        public void SetupOnlinePlayerList()
        {
            GroupPanelWidget.IsVisible = false;
            PlayerListWidget.IsVisible = true;
            GroupPlayerListWidget.IsVisible = false;
            BlackPlayerListWidget.IsVisible = false;
            OpenOnlinePlayersPanel.SetImageColor(Color.White);
            OpenGroupPlayerPanel.SetImageColor(Color.Gray);
            OpenBlackPlayerPanel.SetImageColor(Color.Gray);
            HideOrOpenPanel.SetImageColor(Color.Gray);
            PlayerListWidget.RefreshList();
        }

        public void SetupGroupPanelList()
        {
            GroupPanelWidget.IsVisible = true;
            PlayerListWidget.IsVisible = false;
            GroupPlayerListWidget.IsVisible = false;
            BlackPlayerListWidget.IsVisible = false;
            OpenOnlinePlayersPanel.SetImageColor(Color.Gray);
            OpenGroupPlayerPanel.SetImageColor(Color.White);
            OpenBlackPlayerPanel.SetImageColor(Color.Gray);
            HideOrOpenPanel.SetImageColor(Color.Gray);
        }

        public void SetupGroupPlayerList()
        {
            GroupPanelWidget.IsVisible = false;
            PlayerListWidget.IsVisible = false;
            GroupPlayerListWidget.IsVisible = true;
            BlackPlayerListWidget.IsVisible = false;
            OpenOnlinePlayersPanel.SetImageColor(Color.Gray);
            OpenGroupPlayerPanel.SetImageColor(Color.White);
            OpenBlackPlayerPanel.SetImageColor(Color.Gray);
            HideOrOpenPanel.SetImageColor(Color.Gray);
            GroupPlayerListWidget.RefreshList();
        }

        public void SetupBlackPlayerList()
        {
            GroupPanelWidget.IsVisible = false;
            PlayerListWidget.IsVisible = false;
            GroupPlayerListWidget.IsVisible = false;
            BlackPlayerListWidget.IsVisible = true;
            OpenOnlinePlayersPanel.SetImageColor(Color.Gray);
            OpenGroupPlayerPanel.SetImageColor(Color.Gray);
            OpenBlackPlayerPanel.SetImageColor(Color.White);
            HideOrOpenPanel.SetImageColor(Color.Gray);
            BlackPlayerListWidget.RefreshList();
        }

        public override void Update()
        {
            if (OpenOnlinePlayersPanel.IsClicked)
            {
                _newShowList = 0;
            }

            if (OpenGroupPlayerPanel.IsClicked)
            {
                _newShowList = 1;
            }

            if (OpenBlackPlayerPanel.IsClicked)
            {
                _newShowList = 2;
            }

            if (HideOrOpenPanel.IsClicked)
            {
                if (RightContoll.IsVisible)
                {
                    OpenBlackPlayerPanel.IsVisible = false;
                    OpenGroupPlayerPanel.IsVisible = false;
                    OpenOnlinePlayersPanel.IsVisible = false;
                    RightContoll.IsVisible = false;
                    HideOrOpenPanel.SetImageColor(Color.White);
                    Size = MinSize;
                }
                else
                {
                    OpenBlackPlayerPanel.IsVisible = true;
                    OpenGroupPlayerPanel.IsVisible = true;
                    OpenOnlinePlayersPanel.IsVisible = true;
                    RightContoll.IsVisible = true;
                    HideOrOpenPanel.SetImageColor(Color.Gray);
                    Size = MaxSize;
                }
            }

            if (_currentShowList != _newShowList)
            {
                RefreshView();
            }
        }
    }
}
