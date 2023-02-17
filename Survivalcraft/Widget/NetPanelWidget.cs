
using Engine;
using Engine.Graphics;

namespace Game
{
    public class NetPanelWidget : CanvasWidget
    {
        //组队面板
        private GameWidget GameWidget;
        public NetPlayerListWidget PlayerListWidget, GroupPlayerListWidget, BlackPlayerListWidget;
        private BitmapButtonWidget OpenGroupPlayerPanel, OpenOnlinePlayersPanel, OpenBlackPlayerPanel;
        public NetGroupPanelWidget GroupPanelWidget;
        public SubsystemPlayers subsystemPlayers;
        public PlayerData PlayerData;
        public byte m_switch;
        public NetPanelWidget(GameWidget gameWidget)
        {
            Subtexture st1 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/server_players_btn"), Vector2.Zero, Vector2.One);
            Subtexture st2 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/server_group_btn"), Vector2.Zero, Vector2.One);
            GameWidget = gameWidget;
            PlayerData = gameWidget.PlayerData;
            PlayerListWidget = new NetPlayerListWidget(PlayerData, 0);
            GroupPlayerListWidget = new NetPlayerListWidget(PlayerData, 1);
            BlackPlayerListWidget = new NetPlayerListWidget(PlayerData, 2);
            GroupPanelWidget = new NetGroupPanelWidget(PlayerData);
            OpenOnlinePlayersPanel = new BitmapButtonWidget() { Size = new Vector2(16), NormalSubtexture = st1, ClickedSubtexture = st1, Margin = new Vector2(2, 4) };
            OpenGroupPlayerPanel = new BitmapButtonWidget() { Size = new Vector2(16), NormalSubtexture = st2, ClickedSubtexture = st2, Margin = new Vector2(2, 4) };
            OpenBlackPlayerPanel = new BitmapButtonWidget() { Size = new Vector2(16), NormalSubtexture = st2, ClickedSubtexture = st2, Margin = new Vector2(2, 4) };
            InitWidgets();
        }

        public void InitWidgets()
        {
            Size = new Vector2(240, 120);
            StackPanelWidget vertical_btn_panel = new StackPanelWidget() { Direction = LayoutDirection.Vertical };
            StackPanelWidget horizontal_page_panel = new StackPanelWidget();
            #region 垂直功能按钮列表
            vertical_btn_panel.AddChildren(OpenOnlinePlayersPanel);
            vertical_btn_panel.AddChildren(new RectangleWidget() { FillColor = Color.White, Size = new Vector2(float.PositiveInfinity, 1) });
            vertical_btn_panel.AddChildren(OpenGroupPlayerPanel);
            if (PlayerData.ServerManager)
            {
                vertical_btn_panel.AddChildren(new RectangleWidget() { FillColor = Color.White, Size = new Vector2(float.PositiveInfinity, 1) });
                vertical_btn_panel.AddChildren(OpenBlackPlayerPanel);
            }
            #endregion
            AddChildren(new RectangleWidget() { FillColor = new Color(0, 0, 0, 75) });
            AddChildren(horizontal_page_panel);
            horizontal_page_panel.AddChildren(vertical_btn_panel);
            horizontal_page_panel.AddChildren(new RectangleWidget() { FillColor = Color.White, Size = new Vector2(1, float.PositiveInfinity) });
            horizontal_page_panel.AddChildren(GroupPanelWidget);
            horizontal_page_panel.AddChildren(PlayerListWidget);
            horizontal_page_panel.AddChildren(GroupPlayerListWidget);
            horizontal_page_panel.AddChildren(BlackPlayerListWidget);
            m_switch = 0;
            RefreshView();
        }

        public void RefreshView()
        {
            switch (m_switch)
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
            BlackPlayerListWidget.RefreshList();
        }

        public override void Update()
        {
            bool r = false;
            if (OpenOnlinePlayersPanel.IsClicked)
            {
                m_switch = 0;
                r = true;

            }
            if (OpenGroupPlayerPanel.IsClicked)
            {
                m_switch = 1;
                r = true;
            }
            if (OpenBlackPlayerPanel.IsClicked)
            {
                m_switch = 2;
                r = true;
            }
            if (r) RefreshView();
        }

    }
}
